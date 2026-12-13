namespace NzbDrone.Core.Statistics;

public class QualityProfileStatistics
{
    public int QualityProfileId { get; set; }
    public string Name { get; set; }
    public int NewspaperCount { get; set; }
    public int IssueFileCount { get; set; }
    public long SizeOnDisk { get; set; }
}
