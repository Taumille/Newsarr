using NzbDrone.Core.NewspaperStats;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace Newsarr.Api.V5.Newspaper;

public class NewspaperStatisticsResource
{
    public int SeasonCount { get; set; }
    public int IssueFileCount { get; set; }
    public int IssueCount { get; set; }
    public int TotalIssueCount { get; set; }
    public int MonitoredIssueCount { get; set; }
    public long SizeOnDisk { get; set; }
    public List<string>? ReleaseGroups { get; set; }
    public List<ReleaseType>? ReleaseTypes { get; set; }
    public List<Quality>? IssueFileQualities { get; set; }

    public decimal PercentOfIssues
    {
        get
        {
            if (IssueCount == 0)
            {
                return 0;
            }

            return (decimal)IssueFileCount / (decimal)IssueCount * 100;
        }
    }
}

public static class NewspaperStatisticsResourceMapper
{
    public static NewspaperStatisticsResource ToResource(this NewspaperStatistics model, List<SeasonResource>? seasons)
    {
        return new NewspaperStatisticsResource
        {
            SeasonCount = seasons?.Count(s => s.SeasonNumber > 0) ?? 0,
            IssueFileCount = model.IssueFileCount,
            IssueCount = model.IssueCount,
            TotalIssueCount = model.TotalIssueCount,
            MonitoredIssueCount = model.MonitoredIssueCount,
            SizeOnDisk = model.SizeOnDisk,
            ReleaseGroups = model.ReleaseGroups,
            ReleaseTypes = model.ReleaseTypes,
            IssueFileQualities = model.IssueFileQualities
        };
    }
}
