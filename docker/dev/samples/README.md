# Sample issue files

Placeholder "issue" files used for manual testing of import, parsing, renaming
and (later) newspaper search. Generate them with:

```bash
docker/dev/samples/make-samples.sh
```

This creates `docker/dev/samples/downloads/` (git-ignored) containing
release-style names such as:

- `Le Monde 2026-12-13.pdf`
- `The Guardian 2026-12-14.pdf`
- `The Economist 2026-12-12.epub`
- `The.Guardian.2026.12.13.RETAIL.PDF-GROUP`

Point a root folder / import path at that directory to exercise the pipeline.
