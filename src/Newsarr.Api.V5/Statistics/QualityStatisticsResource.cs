using NzbDrone.Core.Qualities;
using NzbDrone.Core.Statistics;

namespace Newsarr.Api.V5.Statistics;

public class QualityStatisticsResource
{
    public required Quality Quality { get; set; }
    public int IssueFileCount { get; set; }
    public long SizeOnDisk { get; set; }
}

public static class QualityStatisticsResourceMapper
{
    public static QualityStatisticsResource MapToResource(this QualityStatistics model)
    {
        return new QualityStatisticsResource
        {
            Quality = model.Quality,
            IssueFileCount = model.IssueFileCount,
            SizeOnDisk = model.SizeOnDisk
        };
    }
}
