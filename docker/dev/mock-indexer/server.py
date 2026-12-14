#!/usr/bin/env python3
"""Tiny mock Newznab/Torznab indexer for offline end-to-end testing.

Serves:
  * caps  -> src/NzbDrone.Core.Test/Files/Indexers/Torznab/prowlarr_caps.xml
  * any search -> .../torznab_newspaper.xml (date-based newspaper releases)

Usage:
    python3 docker/dev/mock-indexer/server.py [port]        # default 12345

Then add a Torznab indexer in Newsarr:
    URL      http://host.docker.internal:<port>/
    API Path /api
    API Key  anything
"""
import http.server
import os
import socketserver
import sys

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
CAPS = os.path.join(REPO, "src", "NzbDrone.Core.Test", "Files", "Indexers", "Torznab", "prowlarr_caps.xml")
FEED = os.path.join(REPO, "src", "NzbDrone.Core.Test", "Files", "Indexers", "Torznab", "torznab_newspaper.xml")


class Handler(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        path = CAPS if "t=caps" in self.path else FEED
        with open(path, "rb") as f:
            body = f.read()
        self.send_response(200)
        self.send_header("Content-Type", "application/xml")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *args):
        pass


def main():
    port = int(sys.argv[1]) if len(sys.argv) > 1 else 12345
    socketserver.TCPServer.allow_reuse_address = True
    with socketserver.TCPServer(("", port), Handler) as httpd:
        print(f"mock indexer listening on :{port}")
        httpd.serve_forever()


if __name__ == "__main__":
    main()
