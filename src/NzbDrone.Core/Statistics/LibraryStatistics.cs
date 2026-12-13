using System.Collections.Generic;

namespace NzbDrone.Core.Statistics;

public class LibraryStatistics
{
    public int NewspaperCount { get; set; }
    public int MonitoredNewspaperCount { get; set; }
    public int CompletedNewspaperCount { get; set; }
    public int ContinuingNewspaperCount { get; set; }
    public int EndedNewspaperCount { get; set; }
    public int UpcomingNewspaperCount { get; set; }
    public int DeletedNewspaperCount { get; set; }
    public int StandardNewspaperCount { get; set; }
    public int DailyNewspaperCount { get; set; }
    public int AnimeNewspaperCount { get; set; }
    public int SeasonCount { get; set; }
    public int CompletedSeasonCount { get; set; }
    public int TotalIssueCount { get; set; }
    public int MonitoredIssueCount { get; set; }
    public int DownloadedIssueCount { get; set; }
    public int MissingIssueCount { get; set; }
    public int UnairedIssueCount { get; set; }
    public int IssueFileCount { get; set; }
    public long SizeOnDisk { get; set; }
    public List<QualityProfileStatistics> QualityProfileStatistics { get; set; }
    public List<QualityStatistics> QualityStatistics { get; set; }
    public List<TagStatistics> TagStatistics { get; set; }
}
