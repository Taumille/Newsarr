using NzbDrone.Core.Statistics;

namespace Newsarr.Api.V5.Statistics;

public class TagStatisticsResource
{
    public int TagId { get; set; }
    public required string Label { get; set; }
    public int NewspaperCount { get; set; }
    public int IssueFileCount { get; set; }
    public long SizeOnDisk { get; set; }
}

public static class TagStatisticsResourceMapper
{
    public static TagStatisticsResource MapToResource(this TagStatistics model)
    {
        return new TagStatisticsResource
        {
            TagId = model.TagId,
            Label = model.Label,
            NewspaperCount = model.NewspaperCount,
            IssueFileCount = model.IssueFileCount,
            SizeOnDisk = model.SizeOnDisk
        };
    }
}
