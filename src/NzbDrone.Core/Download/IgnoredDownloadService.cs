using System.Linq;
using NLog;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Download
{
    public interface IIgnoredDownloadService
    {
        bool IgnoreDownload(TrackedDownload trackedDownload);
    }

    public class IgnoredDownloadService : IIgnoredDownloadService
    {
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public IgnoredDownloadService(IEventAggregator eventAggregator,
                                      Logger logger)
        {
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public bool IgnoreDownload(TrackedDownload trackedDownload)
        {
            var newspaper = trackedDownload.RemoteIssue?.Newspaper;

            if (newspaper == null)
            {
                _logger.Warn("Unable to ignore download for unknown newspaper");
                return false;
            }

            var issues = trackedDownload.RemoteIssue.Issues;

            var downloadIgnoredEvent = new DownloadIgnoredEvent
            {
                NewspaperId = newspaper.Id,
                IssueIds = issues.Select(e => e.Id).ToList(),
                Languages = trackedDownload.RemoteIssue.Languages,
                Quality = trackedDownload.RemoteIssue.ParsedIssueInfo.Quality,
                SourceTitle = trackedDownload.DownloadItem.Title,
                DownloadClientInfo = trackedDownload.DownloadItem.DownloadClientInfo,
                DownloadId = trackedDownload.DownloadItem.DownloadId,
                TrackedDownload = trackedDownload,
                Message = "Manually ignored"
            };
            _eventAggregator.PublishEvent(downloadIgnoredEvent);

            return true;
        }
    }
}
