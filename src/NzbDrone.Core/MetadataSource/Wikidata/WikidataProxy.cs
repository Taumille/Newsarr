using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource.Wikidata.Resource;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.Wikidata
{
    /// <summary>
    /// Metadata provider backed by Wikidata's SPARQL endpoint.
    /// Maps a "periodical" (Q1002697) to a <see cref="Series"/>.
    /// </summary>
    public class WikidataProxy : ISeriesInfoProvider, INewSeriesSearchProvider
    {
        private const string SparqlEndpoint = "https://query.wikidata.org/sparql";

        // "periodical" (Q1002697) is a parent class of newspapers, magazines and journals.
        private const string PeriodicalQid = "Q1002697";

        // "daily newspaper" (Q1110794); used as a fallback when a publication has
        // no P2896 publication interval.
        private const string DailyNewspaperQid = "Q1110794";

        private const string LanguageCode = "en";

        // Wikimedia Commons rasterises SVGs on demand when a thumbnail width is
        // requested. Poster logos are displayed at most ~500px tall, so 1000px wide
        // is ample and keeps the response small.
        private const int LogoRenderWidth = 1000;

        private const string CommonsFilePathPrefix = "https://commons.wikimedia.org/wiki/Special:FilePath/";

        private const string PropertyPattern =
            "  OPTIONAL { ?item wdt:P236 ?issn . }\n" +
            "  OPTIONAL { ?item wdt:P7363 ?issnL . }\n" +
            "  OPTIONAL { ?item wdt:P571 ?inception . }\n" +
            "  OPTIONAL { ?item p:P2896 ?intervalStatement . ?intervalStatement psv:P2896 ?ivn . ?ivn wikibase:quantityAmount ?intervalAmount ; wikibase:quantityUnit ?intervalUnit . OPTIONAL { ?intervalStatement pq:P580 ?intervalStart . } OPTIONAL { ?intervalStatement pq:P582 ?intervalEnd . } OPTIONAL { ?intervalStatement pq:P2894 ?intervalDow . } }\n" +
            "  OPTIONAL { ?item wdt:P2894 ?dow . }\n" +
            "  OPTIONAL { ?item wdt:P31 ?instanceOf . }\n" +
            "  OPTIONAL { ?item wdt:P154 ?logo . }\n" +
            "  OPTIONAL { ?item wdt:P495 ?country . }\n" +
            "  OPTIONAL { ?item wdt:P123 ?publisher . }\n" +
            "  OPTIONAL { ?item wdt:P407 ?language . OPTIONAL { ?language wdt:P218 ?langCode . } OPTIONAL { ?language wdt:P219 ?langCode3 . } }\n";

        private readonly IHttpClient _httpClient;
        private readonly ISeriesService _seriesService;
        private readonly Logger _logger;

        public WikidataProxy(IHttpClient httpClient, ISeriesService seriesService, Logger logger)
        {
            _httpClient = httpClient;
            _seriesService = seriesService;
            _logger = logger;
        }

        public SeriesMetadataSource Source => SeriesMetadataSource.Wikidata;

        public Tuple<Series, List<Episode>> GetSeriesInfo(int seriesId)
        {
            var series = LookupByQid(seriesId);

            if (series == null)
            {
                throw new SeriesNotFoundException(seriesId);
            }

            // Issues are generated from the publication interval (Phase 2), not fetched here.
            return new Tuple<Series, List<Episode>>(series, new List<Episode>());
        }

        public List<Series> SearchForNewSeries(string title)
        {
            if (title.IsNullOrWhiteSpace())
            {
                return new List<Series>();
            }

            var term = title.Trim();
            var lower = term.ToLowerInvariant();

            try
            {
                if (lower.StartsWith("issn:"))
                {
                    return LookupByIssn(term.Substring(5).Trim());
                }

                if (lower.StartsWith("wd:") || lower.StartsWith("qid:"))
                {
                    var id = term.Substring(term.IndexOf(':') + 1).Trim().TrimStart('q', 'Q');

                    if (int.TryParse(id, out var qid) && qid > 0)
                    {
                        var series = LookupByQid(qid);
                        return series == null ? new List<Series>() : new List<Series> { ResolveExisting(series) };
                    }

                    return new List<Series>();
                }

                return SearchByTitle(term);
            }
            catch (HttpException ex)
            {
                _logger.Warn(ex, "Search for '{0}' failed. Unable to communicate with Wikidata.", term);
                throw;
            }
        }

        public List<Series> SearchForNewSeriesByImdbId(string imdbId)
        {
            return new List<Series>();
        }

        public List<Series> SearchForNewSeriesByAniListId(int aniListId)
        {
            return new List<Series>();
        }

        public List<Series> SearchForNewSeriesByTmdbId(int tmdbId)
        {
            return new List<Series>();
        }

        public List<Series> SearchForNewSeriesByMyAnimeListId(int malId)
        {
            return new List<Series>();
        }

        private List<Series> SearchByTitle(string title)
        {
            var pattern =
                "  SERVICE wikibase:mwapi {\n" +
                "    bd:serviceParam wikibase:api \"EntitySearch\" ;\n" +
                "                    wikibase:endpoint \"www.wikidata.org\" ;\n" +
                $"                    mwapi:search \"{EscapeString(title)}\" ;\n" +
                $"                    mwapi:language \"{LanguageCode}\" .\n" +
                "    ?item wikibase:apiOutputItem mwapi:item .\n" +
                "  }\n" +
                $"  ?item wdt:P31/wdt:P279* wd:{PeriodicalQid} .";

            // Search results are de-duplicated against the library so an already
            // added publication is returned as the existing series object.
            return MapResults(Execute(BuildQuery(pattern) + "\nLIMIT 50")).Select(ResolveExisting).ToList();
        }

        private Series LookupByQid(int qid)
        {
            var pattern = $"  VALUES ?item {{ wd:Q{qid} }}";

            return MapResults(Execute(BuildQuery(pattern))).FirstOrDefault();
        }

        private List<Series> LookupByIssn(string issn)
        {
            var pattern = $"  ?item wdt:P236 \"{EscapeString(issn)}\" .";

            return MapResults(Execute(BuildQuery(pattern))).Select(ResolveExisting).ToList();
        }

        private string BuildQuery(string pattern)
        {
            return
                "SELECT DISTINCT ?item ?itemLabel ?issn ?issnL ?inception ?intervalAmount ?intervalUnit ?intervalStart ?intervalEnd ?intervalDow ?dow ?instanceOf ?logo ?countryLabel ?publisherLabel ?langCode ?langCode3 WHERE {\n" +
                pattern + "\n" +
                PropertyPattern +
                $"  SERVICE wikibase:label {{ bd:serviceParam wikibase:language \"{LanguageCode},mul\" . }}\n" +
                "}";
        }

        private SparqlResults Execute(string query)
        {
            var request = new HttpRequestBuilder(SparqlEndpoint)
                .AddQueryParam("query", query)
                .AddQueryParam("format", "json")
                .Build();

            request.Headers.Set("Accept", "application/sparql-results+json");

            var response = _httpClient.Get<SparqlResponse>(request);

            return response.Resource?.Results;
        }

        private List<Series> MapResults(SparqlResults results)
        {
            if (results?.Bindings == null)
            {
                return new List<Series>();
            }

            var mapped = new List<Series>();

            foreach (var group in results.Bindings.GroupBy(b => GetValue(b, "item")))
            {
                if (group.Key.IsNullOrWhiteSpace())
                {
                    continue;
                }

                var series = MapSeries(group.Key, group.ToList());

                if (series != null && mapped.All(s => s.TvdbId != series.TvdbId))
                {
                    mapped.Add(series);
                }
            }

            return mapped;
        }

        private Series ResolveExisting(Series series)
        {
            // ISSN is the canonical identity; fall back to the exact entity (QID stored
            // in TvdbId) only when it is another Wikidata publication.
            var byIssn = _seriesService.FindByIssn(series.Issn);

            if (byIssn != null)
            {
                return byIssn;
            }

            var byQid = _seriesService.FindByTvdbId(series.TvdbId);

            if (byQid != null && byQid.MetadataSource == SeriesMetadataSource.Wikidata)
            {
                return byQid;
            }

            return series;
        }

        private Series MapSeries(string itemUri, List<Dictionary<string, SparqlValue>> rows)
        {
            var qid = ParseQid(itemUri);

            if (qid <= 0)
            {
                return null;
            }

            var title = FirstValue(rows, "itemLabel");

            if (title.IsNullOrWhiteSpace())
            {
                return null;
            }

            var intervals = MapIntervalPeriods(rows);

            var publicationInterval = SelectCurrentInterval(intervals)
                ?? MapPublicationInterval(FirstValue(rows, "intervalAmount"), FirstValue(rows, "intervalUnit"));

            // Many newspapers carry no P2896 interval but are typed "daily
            // newspaper" (P31 = Q1110794, directly or via a subclass).
            if (publicationInterval == PublicationIntervalType.Unknown && IsDailyNewspaper(rows))
            {
                publicationInterval = PublicationIntervalType.Daily;
            }

            var printIssn = Issn.Normalize(FirstValue(rows, "issn"));
            var linkingIssn = Issn.Normalize(FirstValue(rows, "issnL"));

            var series = new Series
            {
                TvdbId = qid,
                MetadataSource = SeriesMetadataSource.Wikidata,
                Title = title,
                CleanTitle = Parser.Parser.CleanSeriesTitle(title),
                SortTitle = SeriesTitleNormalizer.Normalize(title, qid),
                TitleSlug = title.ToUrlSlug(),
                Issn = printIssn ?? linkingIssn,
                IssnL = linkingIssn ?? printIssn,
                Network = FirstValue(rows, "publisherLabel"),
                OriginalLanguage = MapLanguage(FirstValue(rows, "langCode") ?? FirstValue(rows, "langCode3")) ?? Language.English,
                Status = SeriesStatusType.Continuing,
                Monitored = true,
                Ratings = new Ratings(),
                PublicationInterval = publicationInterval,
                PublicationIntervals = intervals,

                // The day of week is normally a P2894 qualifier on the P2896
                // publication-interval statement (e.g. Charlie Hebdo: weekly on
                // Wednesday). Some items instead carry P2894 directly.
                PublicationDays = rows.SelectMany(r => new[] { GetValue(r, "intervalDow"), GetValue(r, "dow") })
                                      .Where(v => v.IsNotNullOrWhiteSpace())
                                      .Select(MapDayOfWeek)
                                      .Where(d => d.HasValue)
                                      .Select(d => (int)d.Value)
                                      .Distinct()
                                      .OrderBy(d => d)
                                      .ToList()
            };

            var inception = FirstValue(rows, "inception");

            if (inception.IsNotNullOrWhiteSpace() &&
                DateTime.TryParse(inception, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var firstAired))
            {
                series.FirstAired = firstAired;
                series.Year = firstAired.Year;
            }

            var logo = FirstValue(rows, "logo");

            if (logo.IsNotNullOrWhiteSpace())
            {
                series.Images.Add(new MediaCover.MediaCover
                {
                    CoverType = MediaCoverTypes.Poster,
                    RemoteUrl = ResolveLogoUrl(logo)
                });
            }

            return series;
        }

        private static List<PublicationIntervalPeriod> MapIntervalPeriods(List<Dictionary<string, SparqlValue>> rows)
        {
            return rows.Select(r => new
                    {
                        Amount = GetValue(r, "intervalAmount"),
                        Unit = GetValue(r, "intervalUnit"),
                        Start = GetValue(r, "intervalStart"),
                        End = GetValue(r, "intervalEnd")
                    })
                .Where(x => x.Unit.IsNotNullOrWhiteSpace())
                .Select(x => new PublicationIntervalPeriod
                {
                    Interval = MapPublicationInterval(x.Amount, x.Unit),
                    Start = ParseDate(x.Start),
                    End = ParseDate(x.End)
                })
                .DistinctBy(p => new { p.Interval, p.Start, p.End })
                .ToList();
        }

        private static PublicationIntervalType? SelectCurrentInterval(List<PublicationIntervalPeriod> periods)
        {
            if (periods == null || periods.Count == 0)
            {
                return null;
            }

            var today = DateTime.UtcNow.Date;

            var current = periods.FirstOrDefault(p =>
                (!p.Start.HasValue || p.Start.Value.Date <= today) &&
                (!p.End.HasValue || p.End.Value.Date >= today));

            if (current != null)
            {
                return current.Interval;
            }

            return periods.OrderByDescending(p => p.Start ?? DateTime.MinValue).First().Interval;
        }

        private static DateTime? ParseDate(string value)
        {
            if (value.IsNullOrWhiteSpace())
            {
                return null;
            }

            return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed)
                ? parsed
                : null;
        }

        private static string ResolveLogoUrl(string logo)
        {
            // P154 may come back as a bare file name or as a full commons URL.
            // Force https to avoid an http -> https redirect.
            string url;

            if (logo.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                url = logo;
            }
            else if (logo.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                url = string.Concat("https://", logo.AsSpan("http://".Length));
            }
            else
            {
                url = CommonsFilePathPrefix + Uri.EscapeDataString(logo);
            }

            // Wikidata stores logos (P154) as SVG far more often than as a raster
            // image. The media-cover pipeline is raster-only (ImageSharp cannot decode
            // SVG) and serves every poster with a .jpg name/content type, so a raw SVG
            // can neither be resized nor displayed by a browser. Ask Wikimedia Commons
            // for a rasterised PNG rendition of the SVG instead.
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                uri.Host.Equals("commons.wikimedia.org", StringComparison.OrdinalIgnoreCase) &&
                uri.AbsolutePath.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
            {
                url += (url.Contains('?') ? "&" : "?") + "width=" + LogoRenderWidth;
            }

            return url;
        }

        private static PublicationIntervalType MapPublicationInterval(string amount, string unitUri)
        {
            if (unitUri.IsNullOrWhiteSpace())
            {
                return PublicationIntervalType.Unknown;
            }

            var value = double.TryParse(amount, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 1;

            switch (EntityId(unitUri))
            {
                case "Q573": // day
                    return value < 1 ? PublicationIntervalType.TwiceDaily : PublicationIntervalType.Daily;
                case "Q23387": // week
                    return PublicationIntervalType.Weekly;
                case "Q2993680": // fortnight
                    return PublicationIntervalType.Biweekly;
                case "Q5151": // month
                    if (value >= 6)
                    {
                        return PublicationIntervalType.Semiannual;
                    }

                    if (value >= 3)
                    {
                        return PublicationIntervalType.Quarterly;
                    }

                    return PublicationIntervalType.Monthly;
                case "Q1643308": // quarter
                    return PublicationIntervalType.Quarterly;
                case "Q3955006": // semester
                    return PublicationIntervalType.Semiannual;
                case "Q577": // year
                    return PublicationIntervalType.Annual;
                default:
                    return PublicationIntervalType.Irregular;
            }
        }

        private static Language MapLanguage(string isoCode)
        {
            // P407 (language of work or name) exposes the language's ISO 639-1
            // (P218) or ISO 639-2 (P219) code; Sonarr knows both.
            if (isoCode.IsNullOrWhiteSpace())
            {
                return null;
            }

            return Parser.IsoLanguages.Find(isoCode)?.Language;
        }

        private static bool IsDailyNewspaper(IEnumerable<Dictionary<string, SparqlValue>> rows)
        {
            return rows.Select(r => GetValue(r, "instanceOf"))
                       .Where(v => v.IsNotNullOrWhiteSpace())
                       .Any(v => EntityId(v) == DailyNewspaperQid);
        }

        private static DayOfWeek? MapDayOfWeek(string uri)
        {
            switch (EntityId(uri))
            {
                case "Q105": return DayOfWeek.Monday;
                case "Q127": return DayOfWeek.Tuesday;
                case "Q128": return DayOfWeek.Wednesday;
                case "Q129": return DayOfWeek.Thursday;
                case "Q130": return DayOfWeek.Friday;
                case "Q131": return DayOfWeek.Saturday;
                case "Q132": return DayOfWeek.Sunday;
                default: return null;
            }
        }

        private static int ParseQid(string uri)
        {
            var id = EntityId(uri);

            if (id.IsNullOrWhiteSpace() || !id.StartsWith("Q"))
            {
                return 0;
            }

            return int.TryParse(id.AsSpan(1), out var qid) ? qid : 0;
        }

        private static string EntityId(string uri)
        {
            if (uri.IsNullOrWhiteSpace())
            {
                return null;
            }

            return uri.Substring(uri.LastIndexOf('/') + 1).ToUpperInvariant();
        }

        private static string GetValue(Dictionary<string, SparqlValue> row, string key)
        {
            return row.TryGetValue(key, out var value) ? value.Value : null;
        }

        private static string FirstValue(IEnumerable<Dictionary<string, SparqlValue>> rows, string key)
        {
            return rows.Select(r => GetValue(r, key)).FirstOrDefault(v => v.IsNotNullOrWhiteSpace());
        }

        private static string EscapeString(string value)
        {
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
