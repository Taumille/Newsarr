using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators
{
    public class AggregateReleaseGroup : IAggregateLocalIssue
    {
        public int Order => 1;

        public LocalIssue Aggregate(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            // Prefer ReleaseGroup from DownloadClient/Folder if they're not a multi-issue release
            var releaseGroup = GetReleaseGroup(localIssue.DownloadClientIssueInfo);

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localIssue.FolderIssueInfo);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localIssue.FileIssueInfo);
            }

            localIssue.ReleaseGroup = releaseGroup;

            return localIssue;
        }

        private string GetReleaseGroup(ParsedIssueInfo issueInfo)
        {
            if (issueInfo == null)
            {
                return null;
            }

            return issueInfo.ReleaseGroup;
        }
    }
}
