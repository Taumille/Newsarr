using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public class NewspaperSearchService : IExecute<NewspaperSearchCommand>
    {
        private readonly INewspaperService _newspaperService;
        private readonly IIssueService _issueService;
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly Logger _logger;

        public NewspaperSearchService(INewspaperService newspaperService,
                                   IIssueService issueService,
                                   ISearchForReleases releaseSearchService,
                                   IProcessDownloadDecisions processDownloadDecisions,
                                   Logger logger)
        {
            _newspaperService = newspaperService;
            _issueService = issueService;
            _releaseSearchService = releaseSearchService;
            _processDownloadDecisions = processDownloadDecisions;
            _logger = logger;
        }

        public void Execute(NewspaperSearchCommand message)
        {
            var newspaper = _newspaperService.GetNewspaper(message.NewspaperId);
            var downloadedCount = 0;
            var userInvokedSearch = message.Trigger == CommandTrigger.Manual;

            var issues = _issueService.GetIssueByNewspaper(newspaper.Id)
                .Where(e => e.Monitored &&
                            !e.HasFile &&
                            e.AirDateUtc.HasValue &&
                            e.AirDateUtc.Value.Before(DateTime.UtcNow))
                .ToList();

            foreach (var issue in issues)
            {
                var decisions = _releaseSearchService.IssueSearch(issue, userInvokedSearch, false).GetAwaiter().GetResult();
                var processDecisions = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();
                downloadedCount += processDecisions.Grabbed.Count;
            }

            _logger.ProgressInfo("Newspaper search completed. {0} reports downloaded.", downloadedCount);
        }
    }
}
