using NLog;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public class NewspaperScannedHandler : IHandle<NewspaperScannedEvent>,
                                        IHandle<NewspaperScanSkippedEvent>
    {
        private readonly IIssueMonitoredService _issueMonitoredService;
        private readonly INewspaperService _newspaperService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IIssueRefreshedService _issueRefreshedService;
        private readonly IEventAggregator _eventAggregator;

        private readonly Logger _logger;

        public NewspaperScannedHandler(IIssueMonitoredService issueMonitoredService,
                                    INewspaperService newspaperService,
                                    IManageCommandQueue commandQueueManager,
                                    IIssueRefreshedService issueRefreshedService,
                                    IEventAggregator eventAggregator,
                                    Logger logger)
        {
            _issueMonitoredService = issueMonitoredService;
            _newspaperService = newspaperService;
            _commandQueueManager = commandQueueManager;
            _issueRefreshedService = issueRefreshedService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        private void HandleScanEvents(Newspaper newspaper)
        {
            var addOptions = newspaper.AddOptions;

            if (addOptions == null)
            {
                _issueRefreshedService.Search(newspaper);
                return;
            }

            _logger.Info("[{0}] was recently added, performing post-add actions", newspaper.Title);
            _issueMonitoredService.SetIssueMonitoredStatus(newspaper, addOptions);

            // If both options are enabled search for the whole newspaper, which will only include monitored issues.
            // This way multiple searches for the same newspaper are skipped, though an issue that can't be upgraded
            // may be searched, but the logs will be more explicit.

            if (addOptions.SearchForMissingIssues && addOptions.SearchForCutoffUnmetIssues)
            {
                _commandQueueManager.Push(new NewspaperSearchCommand(newspaper.Id));
            }
            else
            {
                if (addOptions.SearchForMissingIssues)
                {
                    _commandQueueManager.Push(new MissingIssueSearchCommand(newspaper.Id));
                }

                if (addOptions.SearchForCutoffUnmetIssues)
                {
                    _commandQueueManager.Push(new CutoffUnmetIssueSearchCommand(newspaper.Id));
                }
            }

            newspaper.AddOptions = null;
            _newspaperService.RemoveAddOptions(newspaper);

            _eventAggregator.PublishEvent(new NewspaperAddCompletedEvent(newspaper));
        }

        public void Handle(NewspaperScannedEvent message)
        {
            HandleScanEvents(message.Newspaper);
        }

        public void Handle(NewspaperScanSkippedEvent message)
        {
            HandleScanEvents(message.Newspaper);
        }
    }
}
