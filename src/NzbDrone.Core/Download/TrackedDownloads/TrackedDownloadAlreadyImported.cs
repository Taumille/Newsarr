using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.History;

namespace NzbDrone.Core.Download.TrackedDownloads
{
    public interface ITrackedDownloadAlreadyImported
    {
        bool IsImported(TrackedDownload trackedDownload, List<IssueHistory> historyItems);
    }

    public class TrackedDownloadAlreadyImported : ITrackedDownloadAlreadyImported
    {
        private readonly Logger _logger;

        public TrackedDownloadAlreadyImported(Logger logger)
        {
            _logger = logger;
        }

        public bool IsImported(TrackedDownload trackedDownload, List<IssueHistory> historyItems)
        {
            _logger.Trace("Checking if all issues for '{0}' have been imported", trackedDownload.DownloadItem.Title);

            if (historyItems.Empty())
            {
                _logger.Trace("No history for {0}", trackedDownload.DownloadItem.Title);
                return false;
            }

            var allIssuesImportedInHistory = trackedDownload.RemoteIssue.Issues.All(e =>
            {
                var lastHistoryItem = historyItems.FirstOrDefault(h => h.IssueId == e.Id);

                if (lastHistoryItem == null)
                {
                    _logger.Trace("No history for issue: S{0:00}E{1:00} [{2}]", e.SeasonNumber, e.IssueNumber, e.Id);
                    return false;
                }

                _logger.Trace("Last event for issue: S{0:00}E{1:00} [{2}] is: {3}", e.SeasonNumber, e.IssueNumber, e.Id, lastHistoryItem.EventType);

                return lastHistoryItem.EventType == IssueHistoryEventType.DownloadFolderImported;
            });

            _logger.Trace("All issues for '{0}' have been imported: {1}", trackedDownload.DownloadItem.Title, allIssuesImportedInHistory);

            return allIssuesImportedInHistory;
        }
    }
}
