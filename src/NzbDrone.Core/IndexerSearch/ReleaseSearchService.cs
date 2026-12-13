using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public interface ISearchForReleases
    {
        Task<List<DownloadDecision>> IssueSearch(int issueId, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> IssueSearch(Issue issue, bool userInvokedSearch, bool interactiveSearch);
    }

    public class ReleaseSearchService : ISearchForReleases
    {
        private readonly IIndexerFactory _indexerFactory;
        private readonly INewspaperService _newspaperService;
        private readonly IIssueService _issueService;
        private readonly IMakeDownloadDecision _makeDownloadDecision;
        private readonly Logger _logger;

        public ReleaseSearchService(IIndexerFactory indexerFactory,
                                    INewspaperService newspaperService,
                                    IIssueService issueService,
                                    IMakeDownloadDecision makeDownloadDecision,
                                    Logger logger)
        {
            _indexerFactory = indexerFactory;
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

            if (issue.AirDate.IsNullOrWhiteSpace())
            {
                _logger.Error("Issue is missing a publication date. Try refreshing the newspaper info.");
                throw new SearchFailedException("Publication date is missing");
            }

            var airDate = DateTime.ParseExact(issue.AirDate, Issue.AIR_DATE_FORMAT, CultureInfo.InvariantCulture);
            var searchSpec = Get<DailyIssueSearchCriteria>(newspaper, new List<Issue> { issue }, userInvokedSearch, interactiveSearch);
            searchSpec.AirDate = airDate;

            var decisions = await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);

            return DeDupeDecisions(decisions);
        }

        private TSpec Get<TSpec>(Newspaper newspaper, List<Issue> issues, bool userInvokedSearch, bool interactiveSearch)
            where TSpec : SearchCriteriaBase, new()
        {
            var spec = new TSpec();

            spec.Newspaper = newspaper;
            spec.SceneTitles = new List<string> { newspaper.Title };
            spec.Issues = issues;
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
