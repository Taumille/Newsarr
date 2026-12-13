using Newsarr.Http.REST;
using NzbDrone.Core.Statistics;

namespace Newsarr.Api.V5.Statistics;

public class StatisticsResource : RestResource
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
    public required List<QualityProfileStatisticsResource> QualityProfileStatistics { get; set; }
    public required List<QualityStatisticsResource> QualityStatistics { get; set; }
    public required List<TagStatisticsResource> TagStatistics { get; set; }
}

public static class StatisticsResourceMapper
{
    public static StatisticsResource MapToResource(this LibraryStatistics model)
    {
        return new StatisticsResource
        {
            NewspaperCount = model.NewspaperCount,
            MonitoredNewspaperCount = model.MonitoredNewspaperCount,
            CompletedNewspaperCount = model.CompletedNewspaperCount,
            ContinuingNewspaperCount = model.ContinuingNewspaperCount,
            EndedNewspaperCount = model.EndedNewspaperCount,
            UpcomingNewspaperCount = model.UpcomingNewspaperCount,
            DeletedNewspaperCount = model.DeletedNewspaperCount,
            StandardNewspaperCount = model.StandardNewspaperCount,
            DailyNewspaperCount = model.DailyNewspaperCount,
            AnimeNewspaperCount = model.AnimeNewspaperCount,
            SeasonCount = model.SeasonCount,
            CompletedSeasonCount = model.CompletedSeasonCount,
            TotalIssueCount = model.TotalIssueCount,
            MonitoredIssueCount = model.MonitoredIssueCount,
            DownloadedIssueCount = model.DownloadedIssueCount,
            MissingIssueCount = model.MissingIssueCount,
            UnairedIssueCount = model.UnairedIssueCount,
            IssueFileCount = model.IssueFileCount,
            SizeOnDisk = model.SizeOnDisk,
            QualityProfileStatistics = model.QualityProfileStatistics.ConvertAll(QualityProfileStatisticsResourceMapper.MapToResource),
            QualityStatistics = model.QualityStatistics.ConvertAll(QualityStatisticsResourceMapper.MapToResource),
            TagStatistics = model.TagStatistics.ConvertAll(TagStatisticsResourceMapper.MapToResource)
        };
    }
}
