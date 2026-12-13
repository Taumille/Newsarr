namespace NzbDrone.Core.Statistics;

public class TagStatistics
{
    public int TagId { get; set; }
    public string Label { get; set; }
    public int NewspaperCount { get; set; }
    public int IssueFileCount { get; set; }
    public long SizeOnDisk { get; set; }
}
