# Newsarr migration plan

Turn Sonarr (TV series manager) into Newsarr (newspaper / periodical manager)
using **Wikidata** as the metadata source, **ISSN** as the user-facing
identifier, and **issues generated from the Wikidata publication interval**
(`P2896`).

This plan is deliberately incremental. Every phase leaves the app building,
running and testable. **Nothing is renamed or deleted until the feature that
replaces it is proven working.**

---

## 0. Why the previous attempt failed (read this first)

The previous attempt lived on `origin/develop` / `develop-bck-2026` and was
structured as M1 → M8:

| Milestone | What it did |
|---|---|
| M1 | Renamed the whole codebase identity (`Sonarr.*` → `Newsarr.*`) |
| M2 | Added a Wikidata metadata source |
| M3 | Generated issues from the publication interval |
| M4 | Renamed the domain (`Series`→`Newspaper`, `Episode`→`Issue`) — **1,738 files** |
| M5 | "Drop Season" — 24 commits removing seasons |
| M8 | Regenerated OpenAPI — **first time it was tested** |

Problems, in order of severity:

1. **Renamed and deleted before behavior worked.** The rename (`M1`/`M4`) and
   the season removal (`M5`) created thousands of lines of churn before a single
   newspaper could be searched.
2. **Tested only at the end.** By `M8` the DB migrations, API, frontend,
   parser, indexer search and naming were all broken at once, so there was no
   single step to validate.
3. **`tvdbid` was never actually replaced by ISSN.** `TvdbId` stayed an `int`
   (holding the Wikidata QID) and `Issn` was merely *added*.
4. **`P2896` qualifiers were ignored**, so publications whose interval changed
   over time produced wrong issues.

## 1. Ground truth of this repository

| Ref | Meaning |
|---|---|
| `sonarr/main` == local `develop` == `bc54afbdd0` | **Clean stable base** (4.0.x line, `Sonarr.Api.V3`, webpack frontend). |
| `sonarr/develop` | Upstream development line (newer, V5 API, vite). |
| `origin/develop`, `develop-bck-2026` | The broken previous attempt (reference only). |

Working branch: **`newsarr/migration`** (branched from `sonarr/main`).

## 2. Locked decisions

- **D1 Base:** stable `sonarr/main`. Port only the good, self-contained pieces
  of the old attempt (Wikidata proxy, publication-schedule service); do not
  inherit the broken branch.
- **D2 Identity:** the internal numeric key is the Wikidata **QID** (stored in
  `TvdbId` for now). Add a canonical **`Issn`** (+ `IssnL`), make ISSN the
  primary **lookup/display** identifier. A literal `int`→`string` column rename
  is optional and isolated (Phase 4).
- **D3 Issue model:** reuse Sonarr's existing **Daily series** machinery
  (`SeriesTypes.Daily`, `ParsedEpisodeInfo.AirDate`, `GetDailyEpisode`,
  `DailyEpisodeSearchCriteria`, `{AirDate}` naming). A newspaper is a periodic
  "series"; an issue is a date-identified episode.
- **D4 Seasons:** keep `SeasonNumber = year`, `EpisodeNumber = day-of-year` so
  the existing machinery keeps working. Relabel "Season" → "Year" in the UI
  later. Removing seasons is optional and late.
- **D5 Scope:** all periodicals (`Q1002697`); "newspaper" is the default label.

## 3. Target mapping

| Sonarr | Newsarr | Wikidata |
|---|---|---|
| Series | Publication (newspaper / magazine / journal) | `P31/P279* wd:Q1002697` |
| Episode | Issue | generated from `P2896` |
| Season | Year | derived from issue date |
| `TvdbId` (int) | QID internal key + **ISSN** lookup id | QID / `P236`, `P7363` |
| `SeriesType.Daily` | publication interval | `P2896` (+ `P2894`) |
| `AirDate` | issue date | computed |
| `Network` | publisher | `P123` |
| `FirstAired` | inception | `P571` |
| `Genres` | subject | `P136` |
| `Images` | logo | `P154` |
| `Certification` | country | `P495` |
| `Actors`, `Runtime`, `Ratings` | dropped / optional | — |

## 4. Dev environment & test rig

- **Build/test container:** `docker/dev/` (see `docker/dev/README.md`). Pins SDK
  6.0.4xx so the host SDK does not matter.
  - `docker/dev/run.sh dotnet build src/Sonarr.sln -c Debug`
  - `docker/dev/run.sh dotnet test <project> -c Debug`
  - `docker compose -f docker/dev/docker-compose.yml up app` → http://localhost:8989
- **Prowlarr** is reachable outbound at `https://prowlarr.lan` (self-signed,
  API key available). It has ~19 indexers (mostly French trackers) and exposes
  Torznab/Newznab proxies, so it can act as a real indexer for integration
  testing. Note: this is **outbound only** — Prowlarr → Newsarr ("Applications"
  sync) needs inbound access to this PC, which may not exist; add Prowlarr's
  Torznab proxy URL manually in Newsarr instead.
- **Wikidata stub:** tests must not hit the network; record real SPARQL JSON and
  replay it through a stub HTTP layer.

## 5. Test protocol (run at the end of every phase)

1. `dotnet build src/Sonarr.sln` → 0 errors.
2. `dotnet test` on the touched test project → compare to the recorded baseline.
3. Run the app and walk the smoke checklist (§7).
4. Read the logs for new errors/warnings.
5. Spot-check the SQLite DB for the new columns/rows.
6. Commit **one behavior per commit**, describing exactly what changed.

Only proceed to the next phase when the current phase's gate passes.

---

## Phase 0 — Trustworthy baseline (no product change)

- [x] **0.1** Working branch `newsarr/migration` from `sonarr/main`.
- [x] **0.2** Toolchain: the host only has .NET SDK 11, but `src/global.json`
      pins `6.0.405`. Solved with a **Docker dev/build container**
      (`docker/dev/`, SDK 6.0.428 + Node 22 + yarn 1.22). No host SDK change.
      Base image is Debian 11 (EOL), so apt points at `archive.debian.org` and
      Node comes from the official tarball.
- [x] **0.3** `dotnet build src/Sonarr.sln -c Debug` → **Build succeeded, 0
      errors**; `yarn run build` → `_output/UI`; app boots, UI `200`, API `401`.
- [x] **0.4** Unit suites run; baseline recorded below.
- [x] **0.5** Build the test rig (see `docs/test-rig.md`):
      - [x] a **stub Wikidata SPARQL endpoint** — recorded JSON fixtures +
            `HttpClientStub` helper (`Mocker.StubJson<T>(...)`)
      - [x] a **local Torznab mock indexer** (`torznab_newspaper.xml`) plus the
            live Prowlarr at `https://prowlarr.lan`
      - [x] a scratch root folder with sample issue releases
            (`docker/dev/samples/make-samples.sh`)
- [x] **0.6** Manual smoke checklist (§6).

**Gate:** upstream builds, runs, baseline recorded, rig returns a release. ✅

### Baseline record (sonarr/main, `bc54afbdd0`)

Filter used: `Category!=ManualTest&Category!=WINDOWS&Category!=IntegrationTest&Category!=AutomationTest`

| Project | Passed | Failed | Skipped |
|---|---|---|---|
| Sonarr.Libraries.Test | 2 | 0 | 0 |
| Sonarr.Update.Test | 17 | 0 | 0 |
| Sonarr.Api.Test | 29 | 0 | 0 |
| Sonarr.Mono.Test | 50 | 1 | 5 |
| Sonarr.Host.Test | 17 | 0 | 4 |
| Sonarr.Common.Test | 596 | 0 | 39 |
| Sonarr.Core.Test | 4831 | 2 | 26 |
| **Total** | **5542** | **3** | **74** |

The total grows as phases add tests; the invariant to watch is that the **3
failures below stay the only failures**.

**Known pre-existing failures** (present before any Newsarr change — do not
"fix" them as part of feature work):

- `should_return_free_disk_space` (`Sonarr.Mono.Test`) — Docker/overlay filesystem.
- `should_return_warning_when_allowed_hosts_is_whitespace` (`Sonarr.Core.Test`)
- `should_return_warning_when_authentication_is_not_required_for_local_addresses` (`Sonarr.Core.Test`)

Both Core failures come from the "Allowed Hosts" feature logging a warning the
test does not expect; they are in the stable base, not caused by this work.

---

## Phase 1 — Wikidata as a metadata provider (Series model untouched)

- [x] **1.1** Added `Issn`, `IssnL`, `PublicationInterval` (enum),
      `PublicationDays` (list) and `MetadataSource` (enum) to `Series` +
      migration `218`; round-trip test in `SeriesRepositoryFixture`.
- [x] **1.2** `src/NzbDrone.Core/MetadataSource/Wikidata/`: SPARQL DTOs +
      `WikidataProxy`. Search via MediaWiki EntitySearch constrained to
      periodicals; maps label, `P571`, `P123`, `P495`, `P154`, `P236/P7363`,
      `P2896`, `P2894`.
- [x] **1.3** HTTP layer injected; unit tests use `Mocker.StubJson<SparqlResponse>`
      with the recorded fixtures (no network).
- [x] **1.4** Coexistence: a single `MetadataSourceService` implements
      `IProvideSeriesInfo`/`ISearchForNewSeries` and routes to
      `ISeriesInfoProvider`/`INewSeriesSearchProvider` implementations
      (`SkyHookProxy`, `WikidataProxy`) by `Series.MetadataSource`.
- [x] **1.5** `issn:` / `wd:` / `qid:` lookup prefixes route to Wikidata.
- [x] **1.6** *(bugfix)* `OriginalLanguage` mapped from `P407` (language of work
      or name) via the language item's ISO 639-1 (`P218`) / ISO 639-2 (`P219`)
      code, using `IsoLanguages.Find`. Previously every publication defaulted to
      **English** (Charlie Hebdo showed as English instead of French).

**You test:** ✅ unit tests map a known periodical; in the app
*Add Series → Lookup → `issn:0261-3077`* returns The Guardian; adding stores
`Issn=0261-3077`, `PublicationInterval=Daily`, `MetadataSource=Wikidata` in the
DB; refresh routes back to Wikidata. TV search + add still work (Family Guy,
511 episodes).

**Gate:** add-by-ISSN works end-to-end; TV unaffected. ✅

### Design note (why the plan changed slightly)

Sonarr's DI (`AutoAddServices`) auto-registers every implementation of every
interface. If both `SkyHookProxy` and `WikidataProxy` implemented
`IProvideSeriesInfo`, resolving a single instance would fail. So the providers
implement new `ISeriesInfoProvider` / `INewSeriesSearchProvider` contracts, and
one `MetadataSourceService` implements the public interfaces and routes by
`Series.MetadataSource` (persisted, so it survives restarts).

---

## Phase 2 — Generate issues from the publication interval

- [x] **2.1** `PublicationScheduleService.GetIssues(series, from, to)` → dated
      issues (`AirDate`, `SeasonNumber = year`, `EpisodeNumber = day-of-year`).
      Covers daily / twice-daily / weekly(`P2894`) / biweekly / monthly /
      quarterly / semiannual / annual / irregular. Honours **`P2896` qualifiers**
      (`P580` start / `P582` end) via `Series.PublicationIntervals` (migration
      219), picking the interval applicable to each date.
- [x] **2.2** `RefreshSeriesService` generates issues for Wikidata publications;
      seasons derived from issue years.
- [x] **2.3** `SeriesType = Daily` forced for Wikidata publications.
- [x] **2.4** Tests for every interval, stable identity, and refresh
      idempotency (live: 396 daily / 57 weekly issues, unchanged after two
      refreshes).
- [x] **2.5** *(bugfix)* Read the weekly day of week from the **`P2894` qualifier
      on the `P2896` statement** (e.g. Charlie Hebdo: weekly on Wednesday), with
      a direct `wdt:P2894` fallback. Previously only the direct property was
      queried, so publications storing the day as a qualifier fell back to the
      `FirstAired` weekday — Charlie Hebdo (inception Thu 1970-01-01) produced
      **Thursday** issues instead of Wednesday.

**You test:** ✅ add a publication; the calendar/DB shows the right issue days;
refresh twice → issue count stable.

**Gate:** issues correct for all interval types; stable across refreshes. ✅

### Open policy question: issue history window

Issues are generated for a **rolling window (−365 / +30 days)** around today
(`PublicationScheduleService.HistoryDays` / `FutureDays`), because
`RefreshEpisodeService` deletes episodes outside the generated set and does an
O(n²) match. Generating **all** issues since inception (e.g. The Guardian,
1821) would create ~75k rows per publication and make every refresh very slow.
Options: (a) keep the window (current), (b) widen it, or (c) optimise
`RefreshEpisodeService` (dictionary match) and generate full history.

---

## Phase 3 — End-to-end MVP: "newspaper as daily series" 🏁

- [x] **3.1** Indexer search for publications: `NewznabRequestGenerator` now emits a
      plain `t=search&q=<title> <yyyy-MM-dd>` (+ title-only) for Wikidata
      publications, without any `tvdbid`, and no longer requires `season`/`ep`
      support. `DailySeasonSearchCriteria` handled too.
- [x] **3.2** Release parsing verified: `Le Monde 2026-12-14.pdf`,
      `The.Economist.2026.12.12.epub`, `…RETAIL.PDF-GROUP` all parse to the
      right title + date (`DailyEpisodeParserFixture`, 5 new cases).
- [x] **3.3** Daily naming verified: a Wikidata publication uses
      `DailyEpisodeFormat` and `{air-date}` (`FileNameBuilderFixture`).
- [x] **3.4** Grab → import → rename (via the "bypass quality for publications"
      approach):
      - Release for a publication is now **approved** (quality + size checks
        skipped for `MetadataSource == Wikidata`).
      - **Import** works: `.pdf`/`.epub`/… recognised, file imported and linked
        to the correct dated issue.
      - **Rename** preview produces date-based names.
      - Actual download grab is standard Sonarr; with the fixture's fake torrent
        URL it fails on DNS (not our code).

**Live verification (mock indexer):** add The Guardian → add Torznab indexer →
interactive search for 2026-12-14 → release **approved** → file imported as an
EpisodeFile linked to the 2026-12-14 issue → rename preview
`The.Guardian.2026.12.13.pdf` → `The Guardian - 2026-12-13 - 2026-12-13 Unknown.pdf`.

### Phase 3.5 — document file types & decision rules (done)

Decision (yours): **bypass the quality system for publications** rather than add
a new quality.

1. [x] `QualityAllowedByProfileSpecification` and `AcceptableSizeSpecification`
       accept publications (`MetadataSource == Wikidata`).
2. [x] `NotSampleSpecification` and `HasAudioTrackSpecification` accept
       publications on import.
3. [x] `.pdf`, `.epub`, `.mobi`, `.cbr`, `.cbz` recognised in
       `MediaFileExtensions`.
4. [x] Tests for all of the above.

**Gate:** tag `newsarr-mvp`. ✅ (search → approve → import → rename; grab is
standard Sonarr.)

**Known polish for Phase 6:** the default daily format duplicates the date
(`… - 2026-12-13 - 2026-12-13 Unknown`) because the issue Title is the date; a
publication-specific naming format/tokens will fix this.

---

## Phase 4 — Make ISSN the primary identity

- [x] **4.1** `Issn` (print `P236`, falling back to ISSN-L) and `IssnL` (`P7363`,
      falling back to print), **normalised** to `NNNN-NNNX`; migration `220` adds
      an index (kept non-unique — uniqueness is enforced in the app layer).
- [x] **4.2** Lookup by ISSN: the `issn:` prefix (Phase 1) plus
      `SeriesRepository/Service.FindByIssn`, and lookups now return the **existing**
      library series so the UI marks already-added publications.
- [x] **4.3** ISSN shown in the Add-Series result row and on the series details
      page.
- [x] **4.4** `Issn.Normalize` / `Issn.IsValid` (hyphenation, upper-case check
      digit, mod-11 check) with print/ISSN-L fallback.

**You test:** ✅ `issn:0261-3077` returns the normalised ISSN; adding it, then
looking it up again, shows it as already in the library.

### Note on print vs electronic

Both entities (`Q11148` The Guardian, `Q5614018` TheGuardian.com) can link to the
same ISSN-L (`0261-3077`); we store the entity's own `P236` as `Issn` and the
linking one as `IssnL`, so they stay distinct.

---

## Phase 5 — Remove TVDB / SkyHook / other-id remnants

- [x] **5.1** Removed `DataAugmentation/DailySeries` (the cloud `/dailyseries`
      call). SkyHook was its only consumer; publications know their own interval.
- [x] **5.2** Deleted the SkyHook provider, its resources, `SkyHookException`,
      the `SkyHookTvdb` request factory and their tests. `MetadataSourceService`
      is now **Wikidata-only**.
- [x] **5.3** IMDb/TMDb/MAL/AniList lookups return empty (Wikidata doesn't
      support them); the dispatcher no longer routes to a TVDB provider.
- [x] **5.4** Xem/scene mapping is inert for publications
      (`UseSceneNumbering == false`), so it was left in place rather than
      removed.

**You test:** ✅ app boots with no references left; Wikidata lookup/add/refresh
work; TV search now returns nothing.

**Consequence:** TV series can no longer be added or refreshed — Wikidata
publications are the only metadata source now.

### Follow-up from this phase (not done)

`Series` still carries `ImdbId`/`TvdbId`/`TvRageId`/`TvMazeId`/`TmdbId`/
`MalIds`/`AniListIds` and the `SeriesMetadataSource.Tvdb` enum value. They are
unused for new publications but stripping them is a schema/UI change best done
with the rename (Phase 10).

---

## Phase 6 — Issue search, parsing, naming, file types

- [x] **6.1** Date-based per-issue and per-year search — delivered in Phase 3
      (`DailyEpisodeSearchCriteria` / `DailySeasonSearchCriteria` publication
      path).
- [x] **6.2** Naming: added `{Issn}` and `{Issue Date}` (alias of `{Air Date}`)
      tokens, and publications now **drop the `{Episode Title}` token** (with one
      adjacent separator) so the issue date isn't duplicated. Verified:
      `{Series Title} - {Air-Date} - {Episode Title} {Quality Full}` →
      `The Guardian - 2026-12-14 HDTV-720p`.
- [~] **6.3** Folder scheme — publications use the existing `{Series Title}`
      folder (and `Season {season}` only if SeasonFolder is enabled). A dedicated
      `Year` folder scheme is a config choice, not yet defaulted.
- [x] **6.4** `.pdf`/`.epub`/`.mobi`/`.cbr`/`.cbz` recognised — delivered in
      Phase 3.5 (quality bypassed for publications).

**You test:** rename preview for a publication shows no duplicated date; the
naming modal lists `{Issn}` / `{Issue Date}`.

### Later (not blocking): a dedicated publication quality

Documents currently report `Quality.Unknown` (profile bypassed). A proper
`Newspaper`/`Document` quality with per-format tiers is still deferred.

### Phase 6.5 — native-language / month-only issue dates (bugfix)

Periodicals are downloaded with their own native issue label rather than an ISO
date, e.g. `Charlie Hebdo - 11 Mars 2026.pdf` or `Causeur - Avril 2026.pdf`.
The parser only understood numeric dates, so these files never matched an issue
and could not be auto-imported.

- [x] **6.5.1** `Parser` now understands **month names** (English + French, accent
      tolerant) in `DD Month YYYY` form (`Charlie Hebdo - 11 Mars 2026`) and
      **month + year** form (`Causeur - Avril 2026`), plus numeric `MM.YYYY`
      (`Causeur - 09.2026`).
- [x] **6.5.2** Month/year-only dates are stored as `yyyy-MM`; the matching layer
      (`ParsingService.GetDailyEpisode`) resolves them to **the single issue in
      that month** (monthly publications), leaving ambiguous months unmatched.
- [x] **6.5.3** Tests: 12 parser cases + 2 matching cases.
- [x] **6.5.4** Live: 6 files (`Causeur - Avril 2026`, `Causeur - 09.2026`,
      `Causeur - Décembre 2026`, `Charlie Hebdo - 11 Mars 2026 / 10 Juin 2026 /
      12 Août 2026`) all matched to the correct issue with no rejections.

**Caveats:** month-only matching requires exactly one issue in that month
(monthly/quarterly); a weekly publication needs a full date. Only English and
French month names are recognised so far (the map is easy to extend).

---

### Phase 6.6 — rasterise SVG logos (bugfix)

Only publications whose Wikidata logo (P154) happened to be a raster image got a
poster; every SVG logo was silently dropped. Reproduced with Charlie Hebdo: the
stored `poster.jpg` was the raw SVG bytes and the resize step failed, so no
thumbnail existed and the browser refused to render an SVG served as `image/jpeg`.

- [x] **6.6.1** `WikidataProxy.ResolveLogoUrl` now requests a **PNG rendition**
      from Commons for SVG logos (`Special:FilePath/File.svg?width=1000`), which
      the raster-only media pipeline can resize and browsers can display. Raster
      logos are left untouched.
- [x] **6.6.2** Tests: SVG logo gets the `width` rendition; raster logo unchanged.
- [x] **6.6.3** Live: Charlie Hebdo + Causeur now both produce a decodable
      `poster.jpg` **and** `poster-250/500.jpg`, with no resize errors.

**Note:** existing libraries self-heal — the logo URL changes, so
`CoverAlreadyExistsSpecification` (size comparison) triggers a re-download on the
next refresh. `Courrier international` has no `P154` on Wikidata, so it stays
without a logo until added upstream.

---

### Phase 6.7 — decomposed accents & French ordinal days (bugfix)

Two native issue labels still failed to parse, so their downloads never matched
an issue (e.g. `Charlie Hebdo - 1er Juillet 2026` and
`Charlie Hebdo - 9 Décembre 2026`):

- [x] **6.7.1** **Decomposed Unicode (NFD).** Linux/macOS filesystems and some
      torrent sources store accented names as base letter + combining mark
      (`De` + U+0301 + `cembre`), which the month regex (`d[eé]cembre`) did not
      match. `ParseTitle` now normalises the release title to precomposed **NFC**
      before matching, so `décembre`, `février`, `août` match regardless of form.
- [x] **6.7.2** **French (and English) ordinal day suffixes.** `1er Juillet 2026`
      made `1er` part of the title (→ month-only, ambiguous). The day group now
      accepts an optional ordinal suffix (`1er`, `1re`, `2nd`, `3e`, `1st`, …).
- [x] **6.7.3** Tests: NFC/NFD month names, `1er`, and NFD `août`/`février`.
- [x] **6.7.4** Live: with NFD filenames on disk, `1er Juillet 2026`,
      `9/2 Décembre 2026` (NFD) and `12 Août 2026` (NFD) all match the correct
      issue with no rejections.

---

### Phase 6.8 — article/issue-number noise in date titles (bugfix)

More native labels failed to match because of text between the publication name
and the issue date rather than the date itself:

- [x] **6.8.1** A trailing French/English article before the date is stripped
      (`Charlie Hebdo du 7 Octobre 2026` → `Charlie Hebdo`,
      `Le Monde du 3 Décembre 2026` → `Le Monde`).
- [x] **6.8.2** A glued-on issue number is stripped
      (`Charlie Hebdo 1739 20251119` → `Charlie Hebdo`, date `2025-11-19`).
      Only applied to date-based (daily) releases, and only to a single trailing
      3–4 digit token, so genuine numeric titles are left alone.
- [x] **6.8.3** Tests: article forms (fr) and the issue-number form.
- [x] **6.8.4** Live: `Charlie Hebdo du 7 Octobre 2026`,
      `Charlie Hebdo 1789 20261209` and `Le Monde du 3 Décembre 2026` all match.
- [x] **6.8.5** Month-only `YYYY_MM` / `YYYY-MM` / `YYYY.MM` dates are recognised
      (`Causeur_2026_06_fr` → `2026-06`), resolving to the single issue in that
      month. Guarded so it never shadows a full `YYYY-MM-DD` date.

---

### Phase 6.9 — inexact fallback for noisy issue titles (bugfix)

Some labels carry a weekday or "N <issue number>" between the name and the date,
e.g. `Charlie Hebdo du Mercredi 04 Mars 2026` and
`Charlie.Hebdo.N.1746.7.Janvier.2026`. These can't be safely stripped in the
parser (a publication may legitimately be named `Le Journal du Dimanche`), so the
*matching* layer resolves them instead.

- [x] **6.9.1** `ParsingService.GetSeries` and `FindSeries` fall back to
      `FindByTitleInexact` for **date-based** releases only, when the exact title
      (and title-without-year) lookup fails. Exact matches are still tried first,
      so `Le Journal du Dimanche - 29 Novembre 2026` resolves to the full name.
- [x] **6.9.2** Tests: noisy daily titles use the fallback; standard titles do not.
- [x] **6.9.3** Live: `Charlie Hebdo du Mercredi 04 Mars 2026` (2026-03-04) and
      `Charlie.Hebdo.N.1746.7.Janvier.2026` (2026-01-07) both match.

**Not fixed (by design / data):** `Causeur_2025_06_fr` and
`Charlie Hebdo 1739 20251119` fall outside the −365 day history window
(issues start 2025-12-15), so no issue exists to match. `La Tribune - 5 Décembre
2026` still matches no issue because La Tribune has no `P2896` interval upstream
(0 issues generated).

---

### Phase 6.10 — refresh now applies updated Wikidata metadata (bugfix)

Refreshing an existing publication did **not** pick up upstream changes to its
interval or publish day (e.g. adding `P2894 = Sunday` to Le Journal du Dimanche
left it generating issues on the old weekday). The only workaround was to delete
and re-add the series.

- **Cause:** `WikidataProxy.MapResults` ran `ResolveExisting` for every result,
  which returns the *stored* series when one already exists. `GetSeriesInfo`
  (used by refresh) therefore handed back the stale stored series, so
  `RefreshSeriesService` copied the old values onto themselves and regenerated
  the old schedule.
- [x] **6.10.1** `ResolveExisting` is applied only in the **search/lookup** paths
      (title search, ISSN lookup, `wd:` lookup), where de-duplicating against the
      library is intended. `GetSeriesInfo` now returns the freshly mapped data.
- [x] **6.10.2** Test: `GetSeriesInfo` returns fresh metadata (not the stored
      series) when the publication already exists.
- [x] **6.10.3** Live: with a stored series forced to `PublicationDays=[]` /
      interval `Unknown`, a `RefreshSeries` re-read the data (`[0]`, Weekly) and
      regenerated Sunday issues including `2026-11-08`.

---

### Branding — Newsarr icon + red accent

The official Newsarr logo (red newspaper mark) replaces every Sonarr icon, and
the UI's dominant colour changes from Sonarr blue to Newsarr red (`#e02020`,
dark `#b01818`).

- [x] **Icons** regenerated from the master logo (1024²): browser favicons and
      `favicon.ico`, apple-touch, Android chrome 192/512, Windows mstiles
      (incl. 310×150), `safari-pinned-tab.svg` (traced silhouette), the app
      `Sonarr.ico`, the macOS `sonarr.icns`, the `Logo/` distribution PNGs, and
      the in-app header (`Content/Images/logo.svg`).
- [x] **Accent colour** blue → red in `Styles/Themes/{dark,light}.js`
      (primary/link/button/slider/menu/toolbar/sidebar/hover), the
      `CircularProgressBar` default, the `index.ejs`/`login.html` `mask-icon`
      colour and `browserconfig.xml` tile colour.
- [x] **Notifications** now reference the fork's logo
      (`raw.githubusercontent.com/Taumille/Newsarr/.../Logo/*.png`) instead of
      upstream Sonarr's.
- Internal identifiers that still say blue/Sonarr (e.g. the app name/title
  strings, `window.Sonarr`) are handled in the later rename phase.

---

### Phase 6.11 — "daily newspaper" interval fallback

Many publications carry no `P2896` interval, so no issues were generated and
their downloads could never match. Wikidata does record that they are a
**daily newspaper**, which is enough.

- [x] **6.11.1** The SPARQL pattern also reads `P31` (`?instanceOf`). When the
      interval is `Unknown` and the publication is instance of **daily
      newspaper** (`Q1110794`), the interval becomes **Daily**.
- [x] **6.11.2** Uses direct `P31` (not `P31/P279*`), which would drag in the
      whole class tree (~177 rows per item).
- [x] **6.11.3** Tests (real Wikidata fixtures): Le Parisien (daily newspaper,
      no interval) → Daily; Paris Match (newspaper/magazine, no interval) →
      Unknown.
- [x] **6.11.4** Live: Le Parisien, La Tribune, Libération → Daily, 396 issues
      each; Paris Match stays Unknown.

**Note:** weekly/monthly classes (`Q2305295`, …) are not mapped yet — only the
requested "daily newspaper".

---

### Phase 6.12 — weekly off-day tolerance (bugfix)

Weekly periodicals are sometimes released/dated a day or two either side of the
issue's official weekday (e.g. *Valeurs Actuelles* is a Thursday issue but some
torrents are dated the Wednesday), so the download matched no issue and was
rejected as "Invalid year or issue".

- [x] **6.12.1** `ParsingService.GetDailyEpisode` falls back to the single issue
      within **±3 days** when a full date has no exact match and the publication
      interval is **weekly**. Non-weekly series and ambiguous windows are left
      unmatched.
- [x] **6.12.2** Tests: nearby issue matches; nothing within the week → no match;
      non-weekly series not affected.
- [x] **6.12.3** Live: `Valeurs Actuelles - 14 Octobre 2026` (Wed) → 2026-10-15,
      `Valeurs_Actuelles_2026_09_30` (Wed) → 2026-10-01.

---

## Phase 7 — Calendar, Wanted/Missing, Monitoring

- [ ] **7.1** Calendar by issue date.
- [ ] **7.2** Wanted/Missing date-based.
- [ ] **7.3** Monitor by interval/date + "monitor new issues".

**You test:** each screen and a missing-search run.

---

## Phase 8 — Presentation rename (labels only) to Newspaper / Issue / Year

Scope decision: **labels only** — user-visible English wording. No route, API or
component/file renames (those stay in Phase 10). A publication's "season" is its
**year**, so the UI now says **Year** instead of Season.

- [x] **8.1** `src/NzbDrone.Core/Localization/Core/en.json` values rewritten —
      **339** values: Series→Newspaper(s), Episode(s)→Issue(s), Season(s)→Year(s),
      TVDB→Wikidata, and `{"TV"}`→contextual (Sabnzbd / Plex / sorting). Keys are
      unchanged, so no call-site/route/API change; the app-layer can still look up
      the same keys. Naming-token literals (`{Episode Title}`, `{Season Title}`, …)
      are preserved. Non-English locales are untouched (they fall back to these
      English values only for missing keys; a full translation pass is not in scope).
- [x] **8.2** Frontend hard-coded strings/links (not via `translate`):
      - "The TVDB" details link and the TVDB/Trakt links → **Wikidata**
        (`wikidata.org/wiki/Q<id>`); removed the always-on Trakt link.
      - Add/Import search "tvdb.com" external links → Wikidata.
      - Header search result "TvdbId:" → "Wikidata ID:".
      - Metadata-attribution + Metadata-Source settings panel → Wikidata (dropped
        the TVDB logo image).
      - Parse + Add search placeholders → newspaper examples.
      - Renaming: `MetadataLinkType` "TVDb" → "Wikidata".
- [x] **8.3** Backend user-visible strings: download/import **rejection reasons**,
      manual-import warnings, queue warnings, path/validation messages, notification
      titles/links, exception text, release-type labels, `ParsedEpisodeInfo.ToString`,
      and the naming-preview sample data (e.g. `ReleaseType`, `Unknown Series`→
      `Unknown Newspaper`, `Wrong episode`→`Wrong issue`).
- [x] **8.4** Guard test `LocalizationServiceFixture.english_locale_should_not_use_tv_terminology_outside_naming_tokens`
      fails if any English value reintroduces series/episode/season/tv wording
      (tokens + Plex domain whitelisted).

**Deliberately left (Phase 10 / internal, not user wording):**
- Naming **token names** themselves (`{Series Title}`, `{Episode Title}`,
  `{seasonNumber}`, …) and the token-label strings `EpisodeTitle`/`SeriesTitle`;
  renaming tokens is a naming-behaviour change.
- Parser regexes, DB table/column names, C# type/namespace/member names, log
  (`_logger.*`) message formats, XEM/scene mapping, and Kodi/NFO schema strings
  (`tvshow.nfo`, `uniqueId type="tvdb"`) — these are internal identifiers/format
  contracts.
- Roksbox/WDTV metadata-consumer help text (`Season##`) still describes the
  TV-oriented consumers' actual output layout.
- External doc links (Sonarr wiki anchors) are left as-is.

**You test:** the app shows **Newspapers / Issues / Years**; details/search/metadata
say **Wikidata**; no TVDB links; the naming modal still inserts the existing tokens.

**Gate:** English UI shows no series/episode/season/TVDB wording; build + lint + full
suite green (same 3 pre-existing failures). ✅

---

## Phase 9 — Discovery: Import lists from Wikidata

- [ ] **9.1** Import lists by publisher `P123`, country `P495`, genre `P136`,
      or "all periodicals with an ISSN".
- [ ] **9.2** Exclusions by ISSN.

**You test:** add a list, sync, verify imported publications.

---

## Phase 10 — Internal rename + packaging identity (last, optional)

- [ ] **10.1** Rename C# types/namespaces/projects (`Series`→`Publication`,
      `Episode`→`Issue`, `Tv`→`News`) — isolated commits, full suite each.
- [ ] **10.2** Packaging/CI/logo/README identity.

**You test:** full suite + multi-platform build + fresh install.

---

## Phase 11 — Hardening & release

- [ ] **11.1** Missing-interval / missing-ISSN fallbacks and user overrides.
- [ ] **11.2** Wikidata rate-limit etiquette, caching, User-Agent.
- [ ] **11.3** Performance with many publications.
- [ ] **11.4** Docs, migration notes, release.

---

## 6. Manual smoke checklist (run each phase)

- [ ] Add by ISSN → appears in list with ISSN shown
- [ ] Calendar shows the expected issues
- [ ] Manual search returns the mock release
- [ ] Grab → import → correct path/name
- [ ] Restart app → state persists
- [ ] No new errors/warnings in logs

## 7. Wikidata pitfalls to actively guard against

- `P2896` is a *quantity* (amount + unit) and may have multiple statements with
  start/end qualifiers — do not take the first.
- Many periodicals have **no** `P2896` and no `P236`; provide a default/override.
- `P236` may have several values (print vs online); canonical = `ISSN-L`
  (`P7363`) or print.
- SPARQL has a ~60s timeout and rate limits; cache and set a User-Agent.
- Keep `AirDate` the stable identity; `year` / `day-of-year` must be
  deterministic or refresh creates duplicates.

## 8. Milestone tags

| Tag | Meaning |
|---|---|
| `newsarr-mvp` | Phase 3: add → search → grab → import → rename works |
| `newsarr-identity` | Phase 4: ISSN-first identity |
| `newsarr-clean` | Phase 5: TVDB/SkyHook removed |
| `newsarr-ui` | Phase 8: user-facing Newspaper/Issue |
| `newsarr-1.0` | Phase 11: release |
