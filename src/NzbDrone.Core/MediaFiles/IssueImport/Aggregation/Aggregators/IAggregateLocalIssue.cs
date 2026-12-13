using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators
{
    public interface IAggregateLocalIssue
    {
        int Order { get; }
        LocalIssue Aggregate(LocalIssue localIssue, DownloadClientItem downloadClientItem);
    }
}
