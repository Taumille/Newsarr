using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators
{
    public class AggregateReleaseHash : IAggregateLocalIssue
    {
        public int Order => 1;

        public LocalIssue Aggregate(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            var releaseHash = GetReleaseHash(localIssue.FileIssueInfo);

            if (releaseHash.IsNullOrWhiteSpace())
            {
                releaseHash = GetReleaseHash(localIssue.DownloadClientIssueInfo);
            }

            if (releaseHash.IsNullOrWhiteSpace())
            {
                releaseHash = GetReleaseHash(localIssue.FolderIssueInfo);
            }

            localIssue.ReleaseHash = releaseHash;

            return localIssue;
        }

        private string GetReleaseHash(ParsedIssueInfo issueInfo)
        {
            // ReleaseHash doesn't make sense for a FullSeason, since hashes should be specific to a file
            if (issueInfo == null || issueInfo.FullSeason)
            {
                return null;
            }

            return issueInfo.ReleaseHash;
        }
    }
}
