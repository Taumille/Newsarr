# Test rig

Everything needed to test Newsarr without hitting the network (except when you
explicitly want to). All commands run inside the dev container; see
`docker/dev/README.md`.

## 1. Wikidata fixtures + HTTP stub

Unit tests must never call `query.wikidata.org`. Instead, recorded SPARQL
responses are replayed through a stubbed `IHttpClient`.

- Fixtures: `src/NzbDrone.Core.Test/Files/MetadataSource/Wikidata/`
  - `lookup_qid_guardian.json` — QID lookup (The Guardian, daily, `P2896`=1 day)
  - `lookup_qid_economist.json` — QID lookup (The Economist, weekly, 1 week)
  - `lookup_issn_guardian.json` — ISSN lookup; note it returns **two** entities
    (`Q11148` The Guardian and `Q5614018` TheGuardian.com)
  - `search_guardian.json` — MediaWiki EntitySearch, 22 rows (many without an
    ISSN or interval)
  - `empty.json` — no results
- Stub helper: `src/NzbDrone.Test.Common/HttpClientStub.cs`

```csharp
// In a fixture: Mocker is the AutoMoqer from TestBase.
Mocker.StubJson<SparqlResponse>(ReadAllText("Files/MetadataSource/Wikidata/lookup_qid_guardian.json"));

// Route different responses by request (e.g. by SPARQL query text):
Mocker.StubJson<SparqlResponse>(qidJson,   r => r.Content.Contains("Q11148"));
Mocker.StubJson<SparqlResponse>(searchJson, r => r.Content.Contains("EntitySearch"));
```

`StubRaw(...)` is the same idea for raw body GETs (`Execute`/`ExecuteAsync`),
useful for XML indexer feeds.

### Re-recording fixtures

Fixtures were recorded from the live endpoint with:

```
GET/POST https://query.wikidata.org/sparql
Accept: application/sparql-results+json
User-Agent: Newsarr/0.1 (https://example.invalid; newsarr@example.invalid)
```

The exact queries are the ones the `WikidataProxy` will issue: a `VALUES ?item {
wd:Q… }` lookup, a `?item wdt:P236 "…"` lookup, and a `wikibase:mwapi`
EntitySearch constrained to periodicals (`P31/P279* wd:Q1002697`).

## 2. Indexers

- Fixtures: `src/NzbDrone.Core.Test/Files/Indexers/Torznab/`
  - `torznab_newspaper.xml` — synthetic, date-based newspaper releases
    (`Le Monde 2026-12-14.pdf`, `The Economist 2026-12-12.epub`, …)
  - `prowlarr_caps.xml` — real caps captured from the live Prowlarr
- Use with the existing indexer fixtures, e.g.:
  `Mocker.StubRaw(ReadAllText("Files/Indexers/Torznab/torznab_newspaper.xml"))`.

### Live Prowlarr

Prowlarr is reachable **outbound** at `https://prowlarr.lan` (self-signed
certificate). Each indexer is exposed as a Torznab proxy:

```
https://prowlarr.lan/<indexerId>/api?apikey=<prowlarrApiKey>
```

Add it in Newsarr as a **Torznab** indexer with that base URL + API key. Because
Prowlarr → this PC is likely blocked, do **not** rely on Prowlarr's
"Applications" sync; add the proxy manually.

### Mock indexer (offline)

For a fully offline end-to-end search test:

```bash
python3 docker/dev/mock-indexer/server.py 12345
```

Serves the caps + `torznab_newspaper.xml` feed. In Newsarr add a **Torznab**
indexer with URL `http://host.docker.internal:12345/` (start the app container
with `--add-host=host.docker.internal:host-gateway`), API path `/api`, any key,
and enable RSS/auto/interactive search on the indexer.

## 3. Sample library

```bash
docker/dev/samples/make-samples.sh   # writes docker/dev/samples/downloads/
```

Generates release-style placeholder files for manual import/rename tests.
