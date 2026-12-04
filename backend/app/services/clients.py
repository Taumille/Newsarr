"""Build integration clients from stored settings."""

from __future__ import annotations

from .prowlarr import ProwlarrClient
from .qbittorrent import QBittorrentClient

# Fallbacks used when a timeout setting is missing or malformed. The Prowlarr
# default is deliberately generous: aggregate searches hit every indexer, and a
# single slow tracker used to time out the whole publication search.
DEFAULT_PROWLARR_TIMEOUT = 120.0
DEFAULT_QBITTORRENT_TIMEOUT = 30.0


def _as_float(value: object, default: float) -> float:
    try:
        parsed = float(value)  # type: ignore[arg-type]
    except (TypeError, ValueError):
        return default
    return parsed if parsed > 0 else default


def prowlarr_from_settings(cfg: dict[str, object]) -> ProwlarrClient:
    return ProwlarrClient(
        str(cfg.get("prowlarr_url", "")),
        str(cfg.get("prowlarr_api_key", "")),
        timeout=_as_float(cfg.get("prowlarr_timeout"), DEFAULT_PROWLARR_TIMEOUT),
    )


def qbittorrent_from_settings(cfg: dict[str, object]) -> QBittorrentClient:
    return QBittorrentClient(
        str(cfg.get("qbittorrent_url", "")),
        str(cfg.get("qbittorrent_username", "")),
        str(cfg.get("qbittorrent_password", "")),
        timeout=_as_float(cfg.get("qbittorrent_timeout"), DEFAULT_QBITTORRENT_TIMEOUT),
    )
