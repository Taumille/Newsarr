"""Date parsing shared by search, grabbing and importing.

A release title normally carries the *issue* date (the day the paper is for),
while the indexer's ``publishDate`` is only the *upload* date. Those two often
disagree: an old issue can be re-uploaded months later, and tomorrow's paper is
sometimes put online the day before. Everything downstream should therefore key
off the date written in the title whenever one is present.
"""

from __future__ import annotations

import calendar
import re
from datetime import date, datetime, timezone
from typing import Protocol

# Date spellings commonly found in release/file names.
_DATE_PATTERNS = (
    re.compile(r"(?<!\d)(\d{4})[-_.](\d{1,2})[-_.](\d{1,2})(?!\d)"),
    re.compile(r"(?<!\d)(\d{1,2})[-_.](\d{1,2})[-_.](\d{4})(?!\d)"),
    re.compile(r"(?<!\d)(\d{4})(\d{2})(\d{2})(?!\d)"),
)

_MONTHS = {
    "january": 1,
    "february": 2,
    "march": 3,
    "april": 4,
    "may": 5,
    "june": 6,
    "july": 7,
    "august": 8,
    "september": 9,
    "october": 10,
    "november": 11,
    "december": 12,
    "janvier": 1,
    "fevrier": 2,
    "février": 2,
    "mars": 3,
    "avril": 4,
    "mai": 5,
    "juin": 6,
    "juillet": 7,
    "aout": 8,
    "août": 8,
    "septembre": 9,
    "octobre": 10,
    "novembre": 11,
    "decembre": 12,
    "décembre": 12,
}

# Spelled-out month with a day and year, e.g. "17 September 2026" or the
# dotted release-name style "17.Septembre.2026". Separators accept spaces,
# dots, dashes and underscores.
_MONTH_DATE_RE = re.compile(
    r"(?<!\d)(\d{1,2})(?:st|nd|rd|th|er)?[-_.\s]+([a-zéûôà]+)\.?[-_.\s]+(\d{4})(?!\d)",
    re.IGNORECASE,
)

# A spelled-out month with only a year -- monthly issues usually omit the day,
# e.g. "Le Monde Diplomatique Octobre 2026" or "Octobre.2026".
_MONTH_YEAR_RE = re.compile(
    r"(?<!\d)([a-zéûôà]+)\.?[-_.\s]+(\d{4})(?!\d)", re.IGNORECASE
)


def extract_date_from_filename(value: str) -> date | None:
    """Extract a plausible issue date from a title or file name."""
    text = value or ""

    for pattern in _DATE_PATTERNS[:2]:
        for match in pattern.finditer(text):
            groups = match.groups()
            try:
                if len(groups[0]) == 4:  # YYYY-MM-DD
                    year, month, day = (int(g) for g in groups)
                else:  # DD-MM-YYYY
                    day, month, year = (int(g) for g in groups)
                return date(year, month, day)
            except ValueError:
                continue

    match = _DATE_PATTERNS[2].search(text)
    if match:
        try:
            year, month, day = (int(g) for g in match.groups())
            return date(year, month, day)
        except ValueError:
            pass

    match = _MONTH_DATE_RE.search(text)
    if match:
        month = _MONTHS.get(match.group(2).lower().rstrip("."))
        if month:
            try:
                return date(int(match.group(3)), month, int(match.group(1)))
            except ValueError:
                pass
    return None


def month_year_from(value: str) -> date | None:
    """First day of the month when a title names only a month and a year.

    Monthly issues habitually leave out the day (``Octobre.2026``), so there is
    no exact date to recover; the first of the month is used as the anchor.
    """
    for match in _MONTH_YEAR_RE.finditer(value or ""):
        month = _MONTHS.get(match.group(1).lower().rstrip("."))
        if not month:
            continue
        try:
            return date(int(match.group(2)), month, 1)
        except ValueError:
            continue
    return None


def is_month_only(value: str) -> bool:
    """True when the title carries a month/year but no full day/month/year."""
    return extract_date_from_filename(value) is None and month_year_from(value) is not None


def issue_date_from(title: str, publish_date: datetime | None) -> date | None:
    """Best-effort issue date for a release.

    Prefer a date written in the title (that is the issue date; a month/year
    title anchors to the first of that month); fall back to the indexer's
    publish date, which may instead be an upload date.
    """
    from_title = extract_date_from_filename(title)
    if from_title is not None:
        return from_title
    from_month = month_year_from(title)
    if from_month is not None:
        return from_month
    if publish_date is not None:
        published = publish_date
        if published.tzinfo is None:
            published = published.replace(tzinfo=timezone.utc)
        return published.astimezone(timezone.utc).date()
    return None


def catalog_issue_date(publication, title: str, publish_date: datetime | None) -> date | None:
    """Resolve the catalog issue date for a release.

    Month-only titles are snapped to the publication's scheduled day-of-month
    (monthly/quarterly schedules) so they line up with the generated calendar
    instead of creating a second issue for the same month.
    """
    day = issue_date_from(title, publish_date)
    if day is None or not is_month_only(title):
        return day
    frequency = (getattr(publication, "frequency", "") or "").lower()
    if frequency not in ("monthly", "quarterly"):
        return day
    start = getattr(publication, "start_date", None)
    anchor_day = start.day if start else day.day
    last = calendar.monthrange(day.year, day.month)[1]
    return date(day.year, day.month, min(anchor_day, last))


class _HasIssueDate(Protocol):
    """Anything carrying a release title and an indexer publish date."""

    title: str
    publish_date: datetime | None


def release_issue_date(release: _HasIssueDate) -> date | None:
    """Best-effort issue date for a release object (schemas.Release or a record)."""
    return issue_date_from(release.title, release.publish_date)
