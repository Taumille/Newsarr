using System;
using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Tv
{
    public interface IPublicationScheduleService
    {
        List<Episode> GetIssues(Series series, DateTime from, DateTime to);
        List<Season> GetSeasons(IEnumerable<Episode> issues);
    }

    /// <summary>
    /// Derives dated issues from a publication's interval (Wikidata P2896).
    /// An issue is an <see cref="Episode"/> identified by its date:
    /// SeasonNumber = year, EpisodeNumber = day-of-year (stable across refreshes).
    /// </summary>
    public class PublicationScheduleService : IPublicationScheduleService
    {
        // How far back and forward issues are generated around today.
        public const int HistoryDays = 365;
        public const int FutureDays = 30;

        public List<Episode> GetIssues(Series series, DateTime from, DateTime to)
        {
            var issues = new List<Episode>();

            if (series.PublicationInterval == PublicationIntervalType.Unknown &&
                (series.PublicationIntervals == null || series.PublicationIntervals.Count == 0))
            {
                return issues;
            }

            for (var date = from.Date; date <= to.Date; date = date.AddDays(1))
            {
                if (!IsPublicationDay(series, date))
                {
                    continue;
                }

                issues.Add(new Episode
                {
                    SeriesId = series.Id,
                    SeasonNumber = date.Year,
                    EpisodeNumber = date.DayOfYear,
                    Title = date.ToString(Episode.AIR_DATE_FORMAT),
                    AirDate = date.ToString(Episode.AIR_DATE_FORMAT),
                    AirDateUtc = DateTime.SpecifyKind(date, DateTimeKind.Utc),
                    Monitored = true
                });
            }

            return issues;
        }

        public List<Season> GetSeasons(IEnumerable<Episode> issues)
        {
            return issues.Select(i => i.SeasonNumber)
                         .Distinct()
                         .OrderBy(y => y)
                         .Select(y => new Season { SeasonNumber = y, Monitored = true })
                         .ToList();
        }

        private static bool IsPublicationDay(Series series, DateTime date)
        {
            switch (GetIntervalForDate(series, date))
            {
                case PublicationIntervalType.Daily:
                case PublicationIntervalType.TwiceDaily:
                    return true;

                case PublicationIntervalType.Weekly:
                    return IsScheduledDay(series, date);

                case PublicationIntervalType.Biweekly:
                    return IsScheduledDay(series, date) && IsEvenWeek(date);

                case PublicationIntervalType.Monthly:
                    return date.Day == 1;

                case PublicationIntervalType.Quarterly:
                    return date.Day == 1 && (date.Month - 1) % 3 == 0;

                case PublicationIntervalType.Semiannual:
                    return date.Day == 1 && (date.Month == 1 || date.Month == 7);

                case PublicationIntervalType.Annual:
                    return date.Day == 1 && date.Month == 1;

                default:
                    return false;
            }
        }

        private static PublicationIntervalType GetIntervalForDate(Series series, DateTime date)
        {
            if (series.PublicationIntervals != null && series.PublicationIntervals.Count > 0)
            {
                var period = series.PublicationIntervals
                    .Where(p => (!p.Start.HasValue || p.Start.Value.Date <= date.Date) &&
                                (!p.End.HasValue || p.End.Value.Date >= date.Date))
                    .OrderByDescending(p => p.Start ?? DateTime.MinValue)
                    .FirstOrDefault();

                if (period != null)
                {
                    return period.Interval;
                }
            }

            return series.PublicationInterval;
        }

        private static bool IsScheduledDay(Series series, DateTime date)
        {
            if (series.PublicationDays != null && series.PublicationDays.Count > 0)
            {
                return series.PublicationDays.Contains((int)date.DayOfWeek);
            }

            // Fall back to the weekday the publication started on, then Monday.
            var anchor = series.FirstAired ?? series.Added;

            return date.DayOfWeek == (anchor == default ? DayOfWeek.Monday : anchor.DayOfWeek);
        }

        private static bool IsEvenWeek(DateTime date)
        {
            var weeks = (date.Date - new DateTime(2000, 1, 3)).Days / 7;

            return weeks % 2 == 0;
        }
    }
}
