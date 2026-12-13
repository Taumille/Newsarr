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
            // Prefer ReleaseGroup from DownloadClient/Folder if they're not a season pack
            var releaseGroup = GetReleaseGroup(localIssue.DownloadClientIssueInfo, true);

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localIssue.FolderIssueInfo, true);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localIssue.FileIssueInfo, false);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localIssue.DownloadClientIssueInfo, false);
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = GetReleaseGroup(localIssue.FolderIssueInfo, false);
            }

            localIssue.ReleaseGroup = releaseGroup;

            return localIssue;
        }

        private string GetReleaseGroup(ParsedIssueInfo issueInfo, bool skipFullSeason)
        {
            if (issueInfo == null || (issueInfo.FullSeason && skipFullSeason))
            {
                return null;
            }

            return issueInfo.ReleaseGroup;
        }
    }
}
