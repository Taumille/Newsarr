"""Regression tests for Prowlarr / qBittorrent network error handling.

Two bugs are covered:

* a qBittorrent ``409 Conflict`` on ``/torrents/add`` (the torrent is already
  present) must be treated as a successful add, not a grab failure;
* a transport-level ``httpx`` error (timeout, reset, ...) must be translated
  into the domain error (``ProwlarrError`` / ``QBittorrentError``) so the
  scheduler's ``except ProwlarrError`` guard and the grab paths can recover
  instead of aborting the whole run.

Run with:  PYTHONPATH=. .venv/bin/python tests/network_resilience.py
"""

from __future__ import annotations

import asyncio
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

from app.schemas import Release
from app.services.clients import (
    DEFAULT_PROWLARR_TIMEOUT,
    DEFAULT_QBITTORRENT_TIMEOUT,
    prowlarr_from_settings,
    qbittorrent_from_settings,
)
from app.services.prowlarr import ProwlarrClient, ProwlarrError
from app.services.qbittorrent import QBittorrentClient, QBittorrentError
from app.services.torrent import _bencode, torrent_info_hash

TORRENT = _bencode(
    {b"info": {b"length": 10, b"name": b"x", b"piece length": 1, b"pieces": b"a" * 20}}
)


class AlreadyPresentQbit(BaseHTTPRequestHandler):
    """Logs in fine but reports every add as a duplicate (409)."""

    def log_message(self, *a):
        pass

    def _send(self, text="", status=200):
        body = text.encode()
        self.send_response(status)
        self.send_header("Content-Type", "text/plain")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_POST(self):
        length = int(self.headers.get("Content-Length") or 0)
        if length:
            self.rfile.read(length)
        if self.path.startswith("/api/v2/auth/login"):
            self._send("Ok.")
        else:
            self._send("Conflict", status=409)


class Slow(BaseHTTPRequestHandler):
    """Answers every request, but only after the client timeout has elapsed."""

    def log_message(self, *a):
        pass

    def _send(self, text="", status=200):
        time.sleep(0.5)
        body = text.encode()
        try:
            self.send_response(status)
            self.send_header("Content-Type", "text/plain")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)
        except (BrokenPipeError, ConnectionResetError):
            # The client timed out and hung up; that is the point of the test.
            pass

    def do_GET(self):
        self._send("[]")

    def do_POST(self):
        length = int(self.headers.get("Content-Length") or 0)
        if length:
            self.rfile.read(length)
        self._send("Ok.")


def serve(handler):
    server = ThreadingHTTPServer(("127.0.0.1", 0), handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return server, f"http://127.0.0.1:{server.server_address[1]}"


def main() -> None:
    failures = 0

    def check(label: str, condition: bool, extra: object = "") -> None:
        nonlocal failures
        print(f"  [{'PASS' if condition else 'FAIL'}] {label} {'' if condition else extra}")
        if not condition:
            failures += 1

    release = Release(title="Charlie Hebdo 2026-09-16 [PDF]-Kalyst")

    print("qBittorrent duplicate (409) is treated as already added...")
    qbit_server, qbit_url = serve(AlreadyPresentQbit)
    client = QBittorrentClient(qbit_url, "admin", "pw")
    try:
        got = asyncio.run(client.add(release, torrent_bytes=TORRENT))
        check("409 returns the torrent hash", got == torrent_info_hash(TORRENT), got)
    except QBittorrentError as exc:
        check("409 returns the torrent hash", False, exc)
    qbit_server.shutdown()

    print("Transport errors become domain errors...")
    slow_server, slow_url = serve(Slow)

    async def qbit_add():
        return await QBittorrentClient(slow_url, "admin", "pw", timeout=0.1).add(
            release, torrent_bytes=TORRENT
        )

    try:
        asyncio.run(qbit_add())
        check("qBittorrent timeout -> QBittorrentError", False, "no error raised")
    except QBittorrentError as exc:
        check("qBittorrent timeout -> QBittorrentError", True)
        check("qBittorrent timeout message names the cause", "timeout" in str(exc).lower(), str(exc))
    except Exception as exc:  # noqa: BLE001
        check("qBittorrent timeout -> QBittorrentError", False, repr(exc))

    async def prowlarr_search():
        return await ProwlarrClient(slow_url, "k", timeout=0.1).search("Charlie Hebdo")

    try:
        asyncio.run(prowlarr_search())
        check("Prowlarr timeout -> ProwlarrError", False, "no error raised")
    except ProwlarrError as exc:
        check("Prowlarr timeout -> ProwlarrError", True)
        check("Prowlarr timeout message names the cause", "timeout" in str(exc).lower(), str(exc))
    except Exception as exc:  # noqa: BLE001
        check("Prowlarr timeout -> ProwlarrError", False, repr(exc))

    slow_server.shutdown()

    print("Timeouts come from settings...")
    prowlarr = prowlarr_from_settings(
        {"prowlarr_url": "http://x", "prowlarr_api_key": "k", "prowlarr_timeout": "45"}
    )
    check("prowlarr timeout read from settings", prowlarr.timeout == 45.0, prowlarr.timeout)
    prowlarr = prowlarr_from_settings({"prowlarr_url": "http://x", "prowlarr_api_key": "k"})
    check(
        "prowlarr timeout falls back to the default",
        prowlarr.timeout == DEFAULT_PROWLARR_TIMEOUT,
        prowlarr.timeout,
    )
    qbit = qbittorrent_from_settings({"qbittorrent_url": "http://x", "qbittorrent_timeout": "0"})
    check(
        "non-positive timeout falls back to the default",
        qbit.timeout == DEFAULT_QBITTORRENT_TIMEOUT,
        qbit.timeout,
    )

    print()
    if failures:
        print(f"FAILED: {failures}")
        raise SystemExit(1)
    print("All network-resilience checks passed ✅")


if __name__ == "__main__":
    main()
