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
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.Wikidata
{
    public class WikidataProxy : IProvideNewspaperInfo, ISearchForNewNewspaper
    {
        private const string SparqlEndpoint = "https://query.wikidata.org/sparql";

        // "periodical" (Q1002697) is a parent class of newspapers, magazines and journals.
        private const string PeriodicalQid = "Q1002697";

        private const string PropertyPattern =
            "  OPTIONAL { ?item wdt:P236 ?issn . }\n" +
            "  OPTIONAL { ?item wdt:P7363 ?issnL . }\n" +
            "  OPTIONAL { ?item wdt:P571 ?inception . }\n" +
            "  OPTIONAL { ?item p:P2896/psv:P2896 ?ivn . ?ivn wikibase:quantityAmount ?intervalAmount ; wikibase:quantityUnit ?intervalUnit . }\n" +
            "  OPTIONAL { ?item wdt:P2894 ?dow . }\n" +
            "  OPTIONAL { ?item wdt:P154 ?logo . }\n" +
            "  OPTIONAL { ?item wdt:P495 ?country . }\n" +
            "  OPTIONAL { ?item wdt:P123 ?publisher . }\n";

        private readonly IHttpClient _httpClient;
        private readonly Logger _logger;

        public WikidataProxy(IHttpClient httpClient, Logger logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public Tuple<Newspaper, List<Issue>> GetNewspaperInfo(int newspaperId, Language language, string seasonType)
        {
            var newspaper = LookupByQid(newspaperId, language);

            if (newspaper == null)
            {
                throw new NewspaperNotFoundException(newspaperId);
            }

            // Issues are generated from the publication interval, not fetched from the metadata source.
            return new Tuple<Newspaper, List<Issue>>(newspaper, new List<Issue>());
        }

        public List<Newspaper> SearchForNewNewspaper(string title, Language language)
        {
            if (title.IsNullOrWhiteSpace())
            {
                return new List<Newspaper>();
            }

            var term = title.Trim();
            var lower = term.ToLowerInvariant();

            try
            {
                if (lower.StartsWith("issn:"))
                {
                    return LookupByIssn(term.Substring(5).Trim(), language);
                }

                if (lower.StartsWith("wd:") || lower.StartsWith("qid:"))
                {
                    var id = term.Substring(term.IndexOf(':') + 1).Trim().TrimStart('q', 'Q');

                    if (int.TryParse(id, out var qid) && qid > 0)
                    {
                        var newspaper = LookupByQid(qid, language);
                        return newspaper == null ? new List<Newspaper>() : new List<Newspaper> { newspaper };
                    }

                    return new List<Newspaper>();
                }

                return SearchByTitle(term, language);
            }
            catch (HttpException ex)
            {
                _logger.Warn(ex, "Search for '{0}' failed. Unable to communicate with Wikidata.", term);
                throw;
            }
        }

        public List<Newspaper> SearchForNewNewspaperByImdbId(string imdbId, Language language)
        {
            // Newspapers have no IMDb id.
            return new List<Newspaper>();
        }

        public List<Newspaper> SearchForNewNewspaperByAniListId(int aniListId, Language language)
        {
            return new List<Newspaper>();
        }

        public List<Newspaper> SearchForNewNewspaperByTmdbId(int tmdbId, Language language)
        {
            return new List<Newspaper>();
        }

        public List<Newspaper> SearchForNewNewspaperByMyAnimeListId(int malId, Language language)
        {
            return new List<Newspaper>();
        }

        private List<Newspaper> SearchByTitle(string title, Language language)
        {
            var languageCode = GetLanguageCode(language);

            var query =
                "SELECT DISTINCT ?item ?itemLabel ?issn ?issnL ?inception ?intervalAmount ?intervalUnit ?dow ?logo ?countryLabel ?publisherLabel WHERE {\n" +
                "  SERVICE wikibase:mwapi {\n" +
                "    bd:serviceParam wikibase:api \"EntitySearch\" ;\n" +
                "                    wikibase:endpoint \"www.wikidata.org\" ;\n" +
                $"                    mwapi:search \"{EscapeString(title)}\" ;\n" +
                $"                    mwapi:language \"{languageCode}\" .\n" +
                "    ?item wikibase:apiOutputItem mwapi:item .\n" +
                "  }\n" +
                $"  ?item wdt:P31/wdt:P279* wd:{PeriodicalQid} .\n" +
                PropertyPattern +
                "  SERVICE wikibase:label { bd:serviceParam wikibase:language \"" + languageCode + ",en,mul\" . }\n" +
                "}\n" +
                "LIMIT 50";

            return MapResults(Execute(query), language);
        }

        private Newspaper LookupByQid(int qid, Language language)
        {
            var query = LookupQuery($"VALUES ?item {{ wd:Q{qid} }}", language);

            return MapResults(Execute(query), language).FirstOrDefault();
        }

        private List<Newspaper> LookupByIssn(string issn, Language language)
        {
            var query = LookupQuery($"?item wdt:P236 \"{EscapeString(issn)}\" .", language);

            return MapResults(Execute(query), language);
        }

        private string LookupQuery(string pattern, Language language)
        {
            var languageCode = GetLanguageCode(language);

            return
                "SELECT DISTINCT ?item ?itemLabel ?issn ?issnL ?inception ?intervalAmount ?intervalUnit ?dow ?logo ?countryLabel ?publisherLabel WHERE {\n" +
                $"  {pattern}\n" +
                PropertyPattern +
                "  SERVICE wikibase:label { bd:serviceParam wikibase:language \"" + languageCode + ",en,mul\" . }\n" +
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

            return response.Resource.Results;
        }

        private List<Newspaper> MapResults(SparqlResults results, Language language)
        {
            if (results?.Bindings == null)
            {
                return new List<Newspaper>();
            }

            var mapped = new List<Newspaper>();

            foreach (var group in results.Bindings.GroupBy(b => GetValue(b, "item")))
            {
                if (group.Key.IsNullOrWhiteSpace())
                {
                    continue;
                }

                var newspaper = MapNewspaper(group.Key, group.ToList(), language);

                if (newspaper != null && mapped.All(s => s.TvdbId != newspaper.TvdbId))
                {
                    mapped.Add(newspaper);
                }
            }

            return mapped;
        }

        private Newspaper MapNewspaper(string itemUri, List<Dictionary<string, SparqlValue>> rows, Language language)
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

            var newspaper = new Newspaper
            {
                TvdbId = qid,
                Title = title,
                CleanTitle = title.CleanNewspaperTitle(),
                SortTitle = NewspaperTitleNormalizer.Normalize(title, qid),
                TitleSlug = title.ToUrlSlug(),
                Monitored = true,
                Status = NewspaperStatusType.Continuing,
                OriginalLanguage = Language.English,
                Issn = FirstValue(rows, "issn"),
                IssnL = FirstValue(rows, "issnL"),
                Network = FirstValue(rows, "publisherLabel"),
                OriginalCountry = FirstValue(rows, "countryLabel"),
                NewspaperType = NewspaperTypes.Daily
            };

            var inception = FirstValue(rows, "inception");

            if (inception.IsNotNullOrWhiteSpace() &&
                DateTime.TryParse(inception, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var firstAired))
            {
                newspaper.FirstAired = firstAired;
                newspaper.Year = firstAired.Year;
            }

            newspaper.PublicationInterval = MapPublicationInterval(FirstValue(rows, "intervalAmount"), FirstValue(rows, "intervalUnit"));

            newspaper.PublicationDays = rows.Select(r => GetValue(r, "dow"))
                                        .Where(v => v.IsNotNullOrWhiteSpace())
                                        .Select(MapDayOfWeek)
                                        .Where(d => d.HasValue)
                                        .Select(d => (int)d.Value)
                                        .Distinct()
                                        .OrderBy(d => d)
                                        .ToList();

            var logo = FirstValue(rows, "logo");

            if (logo.IsNotNullOrWhiteSpace())
            {
                newspaper.Images.Add(new MediaCover.MediaCover
                {
                    CoverType = MediaCoverTypes.Poster,
                    RemoteUrl = "https://commons.wikimedia.org/wiki/Special:FilePath/" + Uri.EscapeDataString(logo)
                });
            }

            return newspaper;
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

        private static string GetLanguageCode(Language language)
        {
            var isoLanguage = IsoLanguages.Get(language) ?? IsoLanguages.Get(Language.English);

            return isoLanguage?.TwoLetterCode ?? "en";
        }

        private static string EscapeString(string value)
        {
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
