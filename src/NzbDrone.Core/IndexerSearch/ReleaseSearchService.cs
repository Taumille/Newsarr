using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public interface ISearchForReleases
    {
        Task<List<DownloadDecision>> IssueSearch(int issueId, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> IssueSearch(Issue issue, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> SeasonSearch(int newspaperId, int seasonNumber, bool missingOnly, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> SeasonSearch(int newspaperId, int seasonNumber, List<Issue> issues, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch);
    }

    public class ReleaseSearchService : ISearchForReleases
    {
        private readonly IIndexerFactory _indexerFactory;
        private readonly ISceneMappingService _sceneMapping;
        private readonly INewspaperService _newspaperService;
        private readonly IIssueService _issueService;
        private readonly IMakeDownloadDecision _makeDownloadDecision;
        private readonly Logger _logger;

        public ReleaseSearchService(IIndexerFactory indexerFactory,
                                ISceneMappingService sceneMapping,
                                INewspaperService newspaperService,
                                IIssueService issueService,
                                IMakeDownloadDecision makeDownloadDecision,
                                Logger logger)
        {
            _indexerFactory = indexerFactory;
            _sceneMapping = sceneMapping;
            _newspaperService = newspaperService;
            _issueService = issueService;
            _makeDownloadDecision = makeDownloadDecision;
            _logger = logger;
        }

        public async Task<List<DownloadDecision>> IssueSearch(int issueId, bool userInvokedSearch, bool interactiveSearch)
        {
            var issue = _issueService.GetIssue(issueId);

            return await IssueSearch(issue, userInvokedSearch, interactiveSearch);
        }

        public async Task<List<DownloadDecision>> IssueSearch(Issue issue, bool userInvokedSearch, bool interactiveSearch)
        {
            var newspaper = _newspaperService.GetNewspaper(issue.NewspaperId);

            if (newspaper.NewspaperType == NewspaperTypes.Daily)
            {
                if (string.IsNullOrWhiteSpace(issue.AirDate))
                {
                    _logger.Error("Daily issue is missing an air date. Try refreshing the newspaper info.");
                    throw new SearchFailedException("Air date is missing");
                }

                return await SearchDaily(newspaper, issue, false, userInvokedSearch, interactiveSearch);
            }

            if (newspaper.NewspaperType == NewspaperTypes.Anime)
            {
                if (issue.SeasonNumber == 0 &&
                    issue.SceneAbsoluteIssueNumber == null &&
                    issue.AbsoluteIssueNumber == null)
                {
                    // Search for special issues in season 0 that don't have absolute issue numbers
                    return await SearchSpecial(newspaper, new List<Issue> { issue }, false, userInvokedSearch, interactiveSearch);
                }

                return await SearchAnime(newspaper, issue, false, userInvokedSearch, interactiveSearch);
            }

            if (issue.SeasonNumber == 0)
            {
                // Search for special issues in season 0
                return await SearchSpecial(newspaper, new List<Issue> { issue }, false, userInvokedSearch, interactiveSearch);
            }

            return await SearchSingle(newspaper, issue, false, userInvokedSearch, interactiveSearch);
        }

        public async Task<List<DownloadDecision>> SeasonSearch(int newspaperId, int seasonNumber, bool missingOnly, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var issues = _issueService.GetIssuesBySeason(newspaperId, seasonNumber);

            if (missingOnly)
            {
                issues = issues.Where(e => !e.HasFile).ToList();
            }

            if (issues.Count == 0)
            {
                _logger.Debug("No wanted issues found for season {0}", seasonNumber);
                return new List<DownloadDecision>();
            }

            return await SeasonSearch(newspaperId, seasonNumber, issues, monitoredOnly, userInvokedSearch, interactiveSearch);
        }

        public async Task<List<DownloadDecision>> SeasonSearch(int newspaperId, int seasonNumber, List<Issue> issues, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var newspaper = _newspaperService.GetNewspaper(newspaperId);

            if (newspaper.NewspaperType == NewspaperTypes.Anime)
            {
                return await SearchAnimeSeason(newspaper, issues, monitoredOnly, userInvokedSearch, interactiveSearch);
            }

            if (newspaper.NewspaperType == NewspaperTypes.Daily)
            {
                return await SearchDailySeason(newspaper, issues, monitoredOnly, userInvokedSearch, interactiveSearch);
            }

            var mappings = GetSceneSeasonMappings(newspaper, issues);

            var downloadDecisions = new List<DownloadDecision>();

            foreach (var mapping in mappings)
            {
                if (mapping.SeasonNumber == 0)
                {
                    // search for special issues in season 0
                    downloadDecisions.AddRange(await SearchSpecial(newspaper, mapping.Issues, monitoredOnly, userInvokedSearch, interactiveSearch));
                    continue;
                }

                if (mapping.Issues.Count == 1)
                {
                    var searchSpec = Get<SingleIssueSearchCriteria>(newspaper, mapping, monitoredOnly, userInvokedSearch, interactiveSearch);
                    searchSpec.SeasonNumber = mapping.SeasonNumber;
                    searchSpec.IssueNumber = mapping.IssueMapping.IssueNumber;

                    var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);
                    downloadDecisions.AddRange(decisions);
                }
                else
                {
                    var searchSpec = Get<SeasonSearchCriteria>(newspaper, mapping, monitoredOnly, userInvokedSearch, interactiveSearch);
                    searchSpec.SeasonNumber = mapping.SeasonNumber;

                    var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);
                    downloadDecisions.AddRange(decisions);
                }
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private List<SceneSeasonMapping> GetSceneSeasonMappings(Newspaper newspaper, List<Issue> issues)
        {
            var dict = new Dictionary<SceneSeasonMapping, SceneSeasonMapping>();

            var sceneMappings = _sceneMapping.FindByTvdbId(newspaper.TvdbId);

            // Group the issue by SceneSeasonNumber/SeasonNumber, in 99% of cases this will result in 1 groupedIssue
            var groupedIssues = issues.ToLookup(v => ((v.SceneSeasonNumber ?? v.SeasonNumber) * 100000) + v.SeasonNumber);

            foreach (var groupedIssue in groupedIssues)
            {
                var issueMappings = GetSceneIssueMappings(newspaper, groupedIssue.First(), sceneMappings);

                foreach (var issueMapping in issueMappings)
                {
                    var seasonMapping = new SceneSeasonMapping
                    {
                        Issues = groupedIssue.ToList(),
                        IssueMapping = issueMapping,
                        SceneTitles = issueMapping.SceneTitles,
                        SeasonSceneTitles = issueMapping.SeasonSceneTitles,
                        SearchMode = issueMapping.SearchMode,
                        SeasonNumber = issueMapping.SeasonNumber
                    };

                    if (dict.TryGetValue(seasonMapping, out var existing))
                    {
                        existing.Issues.AddRange(seasonMapping.Issues);
                        existing.SceneTitles.AddRange(seasonMapping.SceneTitles);
                        existing.SeasonSceneTitles.AddRange(seasonMapping.SeasonSceneTitles);
                    }
                    else
                    {
                        dict[seasonMapping] = seasonMapping;
                    }
                }
            }

            foreach (var item in dict)
            {
                item.Value.Issues = item.Value.Issues.Distinct().ToList();
                item.Value.SceneTitles = item.Value.SceneTitles.Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();
                item.Value.SeasonSceneTitles = item.Value.SeasonSceneTitles.Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();
            }

            return dict.Values.ToList();
        }

        private List<SceneIssueMapping> GetSceneIssueMappings(Newspaper newspaper, Issue issue)
        {
            var dict = new Dictionary<SceneIssueMapping, SceneIssueMapping>();

            var sceneMappings = _sceneMapping.FindByTvdbId(newspaper.TvdbId);

            var issueMappings = GetSceneIssueMappings(newspaper, issue, sceneMappings);

            foreach (var issueMapping in issueMappings)
            {
                if (dict.TryGetValue(issueMapping, out var existing))
                {
                    existing.SceneTitles.AddRange(issueMapping.SceneTitles);
                    existing.SeasonSceneTitles.AddRange(issueMapping.SeasonSceneTitles);
                }
                else
                {
                    dict[issueMapping] = issueMapping;
                }
            }

            foreach (var item in dict)
            {
                item.Value.SceneTitles = item.Value.SceneTitles.Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();
                item.Value.SeasonSceneTitles = item.Value.SeasonSceneTitles.Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();
            }

            return dict.Values.ToList();
        }

        private IEnumerable<SceneIssueMapping> GetSceneIssueMappings(Newspaper newspaper, Issue issue, List<SceneMapping> sceneMappings)
        {
            var includeGlobal = true;

            foreach (var sceneMapping in sceneMappings)
            {
                // There are two kinds of mappings:
                // - Mapped on Release Season Number with sceneMapping.SceneSeasonNumber specified and optionally sceneMapping.SeasonNumber. This translates via issue.SceneSeasonNumber/SeasonNumber to specific issues.
                // - Mapped on Issue Season Number with optionally sceneMapping.SeasonNumber. This translates from issue.SceneSeasonNumber/SeasonNumber to specific releases. (Filter by issue.SeasonNumber or globally)

                var ignoreSceneNumbering = sceneMapping.SceneOrigin == "tvdb" || sceneMapping.SceneOrigin == "unknown:tvdb";
                var mappingSceneSeasonNumber = sceneMapping.SceneSeasonNumber.NonNegative();
                var mappingSeasonNumber = sceneMapping.SeasonNumber.NonNegative();

                // Select scene or tvdb on the issue
                var mappedSeasonNumber = ignoreSceneNumbering ? issue.SeasonNumber : (issue.SceneSeasonNumber ?? issue.SeasonNumber);
                var releaseSeasonNumber = sceneMapping.SceneSeasonNumber.NonNegative() ?? mappedSeasonNumber;

                if (mappingSceneSeasonNumber.HasValue)
                {
                    // Apply the alternative mapping (release to scene/tvdb)
                    var mappedAltSeasonNumber = sceneMapping.SeasonNumber.NonNegative() ?? sceneMapping.SceneSeasonNumber.NonNegative() ?? mappedSeasonNumber;

                    // Check if the mapping applies to the current season
                    if (mappedAltSeasonNumber != mappedSeasonNumber)
                    {
                        continue;
                    }
                }
                else
                {
                    // Check if the mapping applies to the current season
                    if (mappingSeasonNumber.HasValue && mappingSeasonNumber.Value != issue.SeasonNumber)
                    {
                        continue;
                    }
                }

                if (sceneMapping.SearchTerm == newspaper.Title && sceneMapping.FilterRegex.IsNullOrWhiteSpace())
                {
                    // Disable the implied mapping if we have an explicit mapping by the same name
                    includeGlobal = false;
                }

                var isSeasonTitle = mappingSceneSeasonNumber.HasValue && newspaper.CleanTitle != sceneMapping.SearchTerm.CleanNewspaperTitle();

                // By default we do a alt title search in case indexers don't have the release properly indexed.  Services can override this behavior.
                var searchMode = sceneMapping.SearchMode ?? (isSeasonTitle ? SearchMode.SearchTitle : SearchMode.Default);

                var seasonSceneTitles = isSeasonTitle ? new List<string> { sceneMapping.SearchTerm } : new List<string>();

                if (ignoreSceneNumbering)
                {
                    yield return new SceneIssueMapping
                    {
                        Issue = issue,
                        SearchMode = searchMode,
                        SceneTitles = new List<string> { sceneMapping.SearchTerm },
                        SeasonSceneTitles = seasonSceneTitles,
                        SeasonNumber = releaseSeasonNumber,
                        IssueNumber = issue.IssueNumber,
                        AbsoluteIssueNumber = issue.AbsoluteIssueNumber
                    };
                }
                else
                {
                    yield return new SceneIssueMapping
                    {
                        Issue = issue,
                        SearchMode = searchMode,
                        SceneTitles = new List<string> { sceneMapping.SearchTerm },
                        SeasonSceneTitles = seasonSceneTitles,
                        SeasonNumber = releaseSeasonNumber,
                        IssueNumber = issue.SceneIssueNumber ?? issue.IssueNumber,
                        AbsoluteIssueNumber = issue.SceneAbsoluteIssueNumber ?? issue.AbsoluteIssueNumber
                    };
                }
            }

            if (includeGlobal)
            {
                yield return new SceneIssueMapping
                {
                    Issue = issue,
                    SearchMode = SearchMode.Default,
                    SceneTitles = new List<string> { newspaper.Title },
                    SeasonSceneTitles = new List<string>(),
                    SeasonNumber = issue.SceneSeasonNumber ?? issue.SeasonNumber,
                    IssueNumber = issue.SceneIssueNumber ?? issue.IssueNumber,
                    AbsoluteIssueNumber = issue.SceneSeasonNumber ?? issue.AbsoluteIssueNumber
                };
            }
        }

        private async Task<List<DownloadDecision>> SearchSingle(Newspaper newspaper, Issue issue, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var mappings = GetSceneIssueMappings(newspaper, issue);

            var downloadDecisions = new List<DownloadDecision>();

            foreach (var mapping in mappings)
            {
                var searchSpec = Get<SingleIssueSearchCriteria>(newspaper, mapping, monitoredOnly, userInvokedSearch, interactiveSearch);
                searchSpec.SeasonNumber = mapping.SeasonNumber;
                searchSpec.IssueNumber = mapping.IssueNumber;

                var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);
                downloadDecisions.AddRange(decisions);
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchDaily(Newspaper newspaper, Issue issue, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var airDate = DateTime.ParseExact(issue.AirDate, Issue.AIR_DATE_FORMAT, CultureInfo.InvariantCulture);
            var searchSpec = Get<DailyIssueSearchCriteria>(newspaper, new List<Issue> { issue }, monitoredOnly, userInvokedSearch, interactiveSearch);
            searchSpec.AirDate = airDate;

            var downloadDecisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchAnime(Newspaper newspaper, Issue issue, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch, bool isSeasonSearch = false)
        {
            var searchSpec = Get<AnimeIssueSearchCriteria>(newspaper, new List<Issue> { issue }, monitoredOnly, userInvokedSearch, interactiveSearch);

            searchSpec.IsSeasonSearch = isSeasonSearch;

            searchSpec.SeasonNumber = issue.SceneSeasonNumber ?? issue.SeasonNumber;
            searchSpec.IssueNumber = issue.SceneIssueNumber ?? issue.IssueNumber;
            searchSpec.AbsoluteIssueNumber = issue.SceneAbsoluteIssueNumber ?? issue.AbsoluteIssueNumber ?? 0;

            var downloadDecisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchSpecial(Newspaper newspaper, List<Issue> issues, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();

            var searchSpec = Get<SpecialIssueSearchCriteria>(newspaper, issues, monitoredOnly, userInvokedSearch, interactiveSearch);

            // build list of queries for each issue in the form: "<newspaper> <issue-title>"
            searchSpec.IssueQueryTitles = issues.Where(e => !string.IsNullOrWhiteSpace(e.Title))
                                                    .Where(e => interactiveSearch || !monitoredOnly || e.Monitored)
                                                    .SelectMany(e => searchSpec.CleanSceneTitles.Select(title => title + " " + SearchCriteriaBase.GetCleanSceneTitle(e.Title)))
                                                    .Distinct(StringComparer.InvariantCultureIgnoreCase)
                                                    .ToArray();

            downloadDecisions.AddRange(await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec));

            // Search for each issue by season/issue number as well
            foreach (var issue in issues)
            {
                // Issue needs to be monitored if it's not an interactive search
                if (!interactiveSearch && monitoredOnly && !issue.Monitored)
                {
                    continue;
                }

                downloadDecisions.AddRange(await SearchSingle(newspaper, issue, monitoredOnly, userInvokedSearch, interactiveSearch));
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchAnimeSeason(Newspaper newspaper, List<Issue> issues, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();

            // Issue needs to be monitored if it's not an interactive search
            // and Ensure issue has an airdate and has already aired
            var issuesToSearch = issues
                .Where(ep => interactiveSearch || !monitoredOnly || ep.Monitored)
                .Where(ep => ep.AirDateUtc.HasValue && ep.AirDateUtc.Value.Before(DateTime.UtcNow))
                .ToList();

            var seasonIssues = issues.Select(e => e.SeasonNumber).Distinct()
                .SelectMany(seasonNumber => _issueService.GetIssuesBySeason(newspaper.Id, seasonNumber))
                .ToList();

            var allIssuesAiredOrAiringSoon = seasonIssues.All(ep => ep.AirDateUtc.HasValue && !ep.AirDateUtc.Value.After(DateTime.UtcNow.AddHours(24)));

            var seasonMappings = GetSceneSeasonMappings(newspaper, issuesToSearch);

            var seasonsToSearch = seasonMappings
                .GroupBy(ep => ep.SeasonNumber)
                .Select(epList => epList.First())
                .ToList();

            foreach (var season in seasonsToSearch)
            {
                var searchSpec = Get<AnimeSeasonSearchCriteria>(newspaper, season, monitoredOnly, userInvokedSearch, interactiveSearch);
                searchSpec.SeasonNumber = season.SeasonNumber;

                searchSpec.SceneTitles = seasonMappings
                    .Where(m => m.SeasonNumber == season.SeasonNumber)
                    .SelectMany(m => m.SceneTitles)
                    .Distinct(StringComparer.InvariantCultureIgnoreCase)
                    .ToList();

                searchSpec.SeasonSceneTitles = seasonMappings
                    .Where(m => m.SeasonNumber == season.SeasonNumber)
                    .SelectMany(m => m.SeasonSceneTitles)
                    .Distinct(StringComparer.InvariantCultureIgnoreCase)
                    .ToList();

                var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);
                downloadDecisions.AddRange(decisions);
            }

            foreach (var issue in issuesToSearch.Where(ep => !allIssuesAiredOrAiringSoon))
            {
                downloadDecisions.AddRange(await SearchAnime(newspaper, issue, monitoredOnly, userInvokedSearch, interactiveSearch, true));
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchDailySeason(Newspaper newspaper, List<Issue> issues, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();

            // Issue needs to be monitored if it's not an interactive search
            // and Ensure issue has an airdate
            var issuesToSearch = issues
                .Where(ep => interactiveSearch || !monitoredOnly || ep.Monitored)
                .Where(ep => ep.AirDate.IsNotNullOrWhiteSpace())
                .ToList();

            foreach (var yearGroup in issuesToSearch.GroupBy(v => DateTime.ParseExact(v.AirDate, Issue.AIR_DATE_FORMAT, CultureInfo.InvariantCulture).Year))
            {
                var yearIssues = yearGroup.ToList();

                if (yearIssues.Count > 1)
                {
                    var searchSpec = Get<DailySeasonSearchCriteria>(newspaper, yearIssues, monitoredOnly, userInvokedSearch, interactiveSearch);
                    searchSpec.Year = yearGroup.Key;

                    downloadDecisions.AddRange(await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec));
                }
                else
                {
                    downloadDecisions.AddRange(await SearchDaily(newspaper, yearIssues.First(), monitoredOnly, userInvokedSearch, interactiveSearch));
                }
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private TSpec Get<TSpec>(Newspaper newspaper, List<Issue> issues, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
            where TSpec : SearchCriteriaBase, new()
        {
            var spec = new TSpec();

            spec.Newspaper = newspaper;
            spec.SceneTitles = _sceneMapping.GetSceneNames(newspaper.TvdbId,
                                                           issues.Select(e => e.SeasonNumber).Distinct().ToList(),
                                                           issues.Select(e => e.SceneSeasonNumber ?? e.SeasonNumber).Distinct().ToList());

            spec.Issues = issues;
            spec.MonitoredIssuesOnly = monitoredOnly;
            spec.UserInvokedSearch = userInvokedSearch;
            spec.InteractiveSearch = interactiveSearch;

            if (!spec.SceneTitles.Contains(newspaper.Title, StringComparer.InvariantCultureIgnoreCase))
            {
                spec.SceneTitles.Add(newspaper.Title);
            }

            return spec;
        }

        private TSpec Get<TSpec>(Newspaper newspaper, SceneIssueMapping mapping, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
            where TSpec : SearchCriteriaBase, new()
        {
            var spec = new TSpec();

            spec.Newspaper = newspaper;
            spec.SceneTitles = mapping.SceneTitles;
            spec.SearchMode = mapping.SearchMode;

            spec.Issues = new List<Issue> { mapping.Issue };
            spec.MonitoredIssuesOnly = monitoredOnly;
            spec.UserInvokedSearch = userInvokedSearch;
            spec.InteractiveSearch = interactiveSearch;

            return spec;
        }

        private TSpec Get<TSpec>(Newspaper newspaper, SceneSeasonMapping mapping, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
            where TSpec : SearchCriteriaBase, new()
        {
            var spec = new TSpec();

            spec.Newspaper = newspaper;
            spec.SceneTitles = mapping.SceneTitles;
            spec.SearchMode = mapping.SearchMode;

            spec.Issues = mapping.Issues;
            spec.MonitoredIssuesOnly = monitoredOnly;
            spec.UserInvokedSearch = userInvokedSearch;
            spec.InteractiveSearch = interactiveSearch;

            return spec;
        }

        private async Task<List<DownloadDecision>> Dispatch(Func<IIndexer, Task<IList<ReleaseInfo>>> searchAction, SearchCriteriaBase criteriaBase)
        {
            var indexers = criteriaBase.InteractiveSearch ?
                _indexerFactory.InteractiveSearchEnabled() :
                _indexerFactory.AutomaticSearchEnabled();

            // Filter indexers to untagged indexers and indexers with intersecting tags
            indexers = indexers.Where(i => i.Definition.Tags.Empty() || i.Definition.Tags.Intersect(criteriaBase.Newspaper.Tags).Any()).ToList();

            _logger.ProgressInfo("Searching indexers for {0}. {1} active indexers", criteriaBase, indexers.Count);

            var tasks = indexers.Select(indexer => DispatchIndexer(searchAction, indexer, criteriaBase));

            var batch = await Task.WhenAll(tasks);

            var reports = batch.SelectMany(x => x).ToList();

            _logger.ProgressDebug("Total of {0} reports were found for {1} from {2} indexers", reports.Count, criteriaBase, indexers.Count);

            // Update the last search time for all issues if at least 1 indexer was searched.
            if (indexers.Any())
            {
                var lastSearchTime = DateTime.UtcNow;
                _logger.Debug("Setting last search time to: {0}", lastSearchTime);

                criteriaBase.Issues.ForEach(e => e.LastSearchTime = lastSearchTime);
                _issueService.UpdateLastSearchTime(criteriaBase.Issues);
            }

            return _makeDownloadDecision.GetSearchDecision(reports, criteriaBase).ToList();
        }

        private async Task<IList<ReleaseInfo>> DispatchIndexer(Func<IIndexer, Task<IList<ReleaseInfo>>> searchAction, IIndexer indexer, SearchCriteriaBase criteriaBase)
        {
            try
            {
                return await searchAction(indexer);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error while searching for {0}", criteriaBase);
            }

            return Array.Empty<ReleaseInfo>();
        }

        private List<DownloadDecision> DeDupeDecisions(List<DownloadDecision> decisions)
        {
            // De-dupe reports by guid so duplicate results aren't returned. Pick the one with the least rejections and higher indexer priority.
            return decisions.GroupBy(d => d.RemoteIssue.Release.Guid)
                .Select(d => d.OrderBy(v => v.Rejections.Count()).ThenBy(v => v.RemoteIssue?.Release?.IndexerPriority ?? IndexerDefinition.DefaultPriority).First())
                .ToList();
        }
    }
}
