"""Shared helpers for describing low-level HTTP client failures."""

from __future__ import annotations

import httpx


def describe_http_error(exc: httpx.HTTPError) -> str:
    """Return a non-empty, human-readable description of an httpx failure.

    Several httpx transport exceptions -- ``ReadTimeout`` and ``ConnectTimeout``
    in particular -- stringify to an empty string. That produced useless log
    lines like ``Could not reach Prowlarr at http://...: `` with no reason at
    all. Fall back to the exception class name, and spell out the common
    timeout case.
    """
    message = str(exc).strip()
    if message:
        return message
    name = type(exc).__name__
    if isinstance(exc, httpx.TimeoutException):
        return f"{name}: the request timed out"
    return name
