#!/usr/bin/env bash
# Generate sample "issue" files for manual testing (import / rename / parse).
# Files are intentionally tiny placeholders; the interesting part is the
# release-style file name.
#
#   docker/dev/samples/make-samples.sh
set -euo pipefail

cd "$(dirname "$0")"
rm -rf downloads
mkdir -p downloads

pdf() { printf '%%PDF-1.4\n%% Newsarr sample: %s\n' "$1" > "downloads/$1"; }
txt() { printf 'Newsarr sample: %s\n' "$1" > "downloads/$1"; }

# Daily newspapers
pdf "Le Monde 2026-12-13.pdf"
pdf "Le Monde 2026-12-14.pdf"
pdf "The Guardian 2026-12-14.pdf"
pdf "Liberation 2026-12-14.pdf"

# Weekly / monthly
txt "The Economist 2026-12-12.epub"
txt "National Geographic 2026-12.pdf"

# A noisy one (extra tags / release group) to exercise the parser
pdf "The.Guardian.2026.12.13.RETAIL.PDF-GROUP"

echo "Generated $(ls -1 downloads | wc -l) sample files in $(pwd)/downloads"
ls -1 downloads
