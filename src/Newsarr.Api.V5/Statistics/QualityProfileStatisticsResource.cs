using NzbDrone.Core.Statistics;

namespace Newsarr.Api.V5.Statistics;

public class QualityProfileStatisticsResource
{
    public int QualityProfileId { get; set; }
    public required string Name { get; set; }
    public int NewspaperCount { get; set; }
    public int IssueFileCount { get; set; }
    public long SizeOnDisk { get; set; }
}

public static class QualityProfileStatisticsResourceMapper
{
    public static QualityProfileStatisticsResource MapToResource(this QualityProfileStatistics model)
    {
        return new QualityProfileStatisticsResource
        {
            QualityProfileId = model.QualityProfileId,
            Name = model.Name,
            NewspaperCount = model.NewspaperCount,
            IssueFileCount = model.IssueFileCount,
            SizeOnDisk = model.SizeOnDisk
        };
    }
}
