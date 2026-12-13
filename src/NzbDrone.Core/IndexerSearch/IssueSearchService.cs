using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public class IssueSearchService : IExecute<IssueSearchCommand>,
                                        IExecute<MissingIssueSearchCommand>,
                                        IExecute<CutoffUnmetIssueSearchCommand>
    {
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly IIssueService _issueService;
        private readonly IIssueCutoffService _issueCutoffService;
        private readonly IQueueService _queueService;
        private readonly Logger _logger;

        public IssueSearchService(ISearchForReleases releaseSearchService,
                                    IProcessDownloadDecisions processDownloadDecisions,
                                    IIssueService issueService,
                                    IIssueCutoffService issueCutoffService,
                                    IQueueService queueService,
                                    Logger logger)
        {
            _releaseSearchService = releaseSearchService;
            _processDownloadDecisions = processDownloadDecisions;
            _issueService = issueService;
            _issueCutoffService = issueCutoffService;
            _queueService = queueService;
            _logger = logger;
        }

        private async Task SearchForBulkIssues(List<Issue> issues, bool monitoredOnly, bool userInvokedSearch)
        {
            _logger.ProgressInfo("Performing search for {0} issues", issues.Count);
            var downloadedCount = 0;
            var groups = new List<IssueSearchGroup>();

            foreach (var newspaper in issues.GroupBy(e => e.NewspaperId))
            {
                foreach (var season in newspaper.Select(e => e).GroupBy(e => e.SeasonNumber))
                {
                    groups.Add(new IssueSearchGroup
                    {
                        NewspaperId = newspaper.Key,
                        SeasonNumber = season.Key,
                        Issues = season.ToList()
                    });
                }
            }

            foreach (var group in groups.OrderBy(g => g.Issues.Min(e => e.LastSearchTime ?? DateTime.MinValue)))
            {
                List<DownloadDecision> decisions;

                var newspaperId = group.NewspaperId;
                var seasonNumber = group.SeasonNumber;
                var groupIssues = group.Issues;

                if (groupIssues.Count > 1)
                {
                    try
                    {
                        decisions = await _releaseSearchService.SeasonSearch(newspaperId, seasonNumber, groupIssues, monitoredOnly, userInvokedSearch, false);
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, "Unable to search for issues in season {0} of [{1}]", seasonNumber, newspaperId);
                        continue;
                    }
                }
                else
                {
                    var issue = groupIssues.First();

                    try
                    {
                        decisions = await _releaseSearchService.IssueSearch(issue, userInvokedSearch, false);
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, "Unable to search for issue: [{0}]", issue);
                        continue;
                    }
                }

                var processed = await _processDownloadDecisions.ProcessDecisions(decisions);

                downloadedCount += processed.Grabbed.Count;
            }

            _logger.ProgressInfo("Completed search for {0} issues. {1} reports downloaded.", issues.Count, downloadedCount);
        }

        private bool IsMonitored(bool issueMonitored, bool newspaperMonitored)
        {
            return issueMonitored && newspaperMonitored;
        }

        public void Execute(IssueSearchCommand message)
        {
            foreach (var issueId in message.IssueIds)
            {
                var decisions = _releaseSearchService.IssueSearch(issueId, message.Trigger == CommandTrigger.Manual, false).GetAwaiter().GetResult();
                var processed = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();

                _logger.ProgressInfo("Issue search completed. {0} reports downloaded.", processed.Grabbed.Count);
            }
        }

        public void Execute(MissingIssueSearchCommand message)
        {
            var monitored = message.Monitored;
            List<Issue> issues;

            if (message.NewspaperId.HasValue)
            {
                issues = _issueService.GetIssueByNewspaper(message.NewspaperId.Value)
                                          .Where(e => e.Monitored == monitored &&
                                                 !e.HasFile &&
                                                 e.AirDateUtc.HasValue &&
                                                 e.AirDateUtc.Value.Before(DateTime.UtcNow))
                                          .ToList();
            }
            else
            {
                var pagingSpec = new PagingSpec<Issue>
                                 {
                                     Page = 1,
                                     PageSize = 1000000,
                                     SortDirection = SortDirection.Ascending,
                                     SortKey = "Id"
                                 };

                if (monitored)
                {
                    pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Newspaper.Monitored == true);
                }
                else
                {
                    pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Newspaper.Monitored == false);
                }

                if (message.NewspaperIds?.Any() == true)
                {
                    pagingSpec.FilterExpressions.Add(e => message.NewspaperIds.Contains(e.NewspaperId));
                }

                if (message.QualityProfileIds?.Any() == true)
                {
                    pagingSpec.FilterExpressions.Add(e => message.QualityProfileIds.Contains(e.Newspaper.QualityProfileId));
                }

                if (message.NewspaperType?.Any() == true)
                {
                    pagingSpec.FilterExpressions.Add(e => message.NewspaperType.Contains(e.Newspaper.NewspaperType));
                }

                issues = _issueService.IssuesWithoutFiles(pagingSpec, true, message.NewspaperTags).Records.ToList();
            }

            var queue = GetQueuedIssueIds();
            var missing = issues.Where(e => !queue.Contains(e.Id)).ToList();

            SearchForBulkIssues(missing, monitored, message.Trigger == CommandTrigger.Manual).GetAwaiter().GetResult();
        }

        public void Execute(CutoffUnmetIssueSearchCommand message)
        {
            var monitored = message.Monitored;

            var pagingSpec = new PagingSpec<Issue>
                             {
                                 Page = 1,
                                 PageSize = 100000,
                                 SortDirection = SortDirection.Ascending,
                                 SortKey = "Id"
                             };

            if (message.NewspaperId.HasValue)
            {
                var newspaperId = message.NewspaperId.Value;
                pagingSpec.FilterExpressions.Add(v => v.NewspaperId == newspaperId);
            }

            if (monitored)
            {
                pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Newspaper.Monitored == true);
            }
            else
            {
                pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Newspaper.Monitored == false);
            }

            if (message.NewspaperIds?.Any() == true)
            {
                pagingSpec.FilterExpressions.Add(e => message.NewspaperIds.Contains(e.NewspaperId));
            }

            if (message.QualityProfileIds?.Any() == true)
            {
                pagingSpec.FilterExpressions.Add(e => message.QualityProfileIds.Contains(e.Newspaper.QualityProfileId));
            }

            if (message.NewspaperType?.Any() == true)
            {
                pagingSpec.FilterExpressions.Add(e => message.NewspaperType.Contains(e.Newspaper.NewspaperType));
            }

            var issues = _issueCutoffService.IssuesWhereCutoffUnmet(pagingSpec, message.NewspaperTags, message.Quality).Records.ToList();
            var queue = GetQueuedIssueIds();
            var cutoffUnmet = issues.Where(e => !queue.Contains(e.Id)).ToList();

            SearchForBulkIssues(cutoffUnmet, monitored, message.Trigger == CommandTrigger.Manual).GetAwaiter().GetResult();
        }

        private List<int> GetQueuedIssueIds()
        {
            return _queueService.GetQueue()
                .Where(q => q.Issues.Any())
                .SelectMany(q => q.Issues.Select(e => e.Id))
                .ToList();
        }
    }
}
