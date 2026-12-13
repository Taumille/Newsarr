using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators
{
    public class AggregateReleaseInfo : IAggregateLocalIssue
    {
        public int Order => 1;

        private readonly IHistoryService _historyService;

        public AggregateReleaseInfo(IHistoryService historyService)
        {
            _historyService = historyService;
        }

        public LocalIssue Aggregate(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            if (downloadClientItem == null)
            {
                return localIssue;
            }

            var grabbedHistories = _historyService.FindByDownloadId(downloadClientItem.DownloadId)
                .Where(h => h.EventType == IssueHistoryEventType.Grabbed)
                .ToList();

            if (grabbedHistories.Empty())
            {
                return localIssue;
            }

            localIssue.Release = new GrabbedReleaseInfo(grabbedHistories);

            return localIssue;
        }
    }
}
