using Newsarr.Api.V5.CustomFormats;
using Newsarr.Api.V5.Issues;
using Newsarr.Api.V5.Newspaper;
using Newsarr.Http.REST;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;

namespace Newsarr.Api.V5.Queue
{
    public class QueueResource : RestResource
    {
        public int? NewspaperId { get; set; }
        public IEnumerable<int> IssueIds { get; set; } = [];
        public List<QueueSeasonResource> Seasons { get; set; } = [];
        public NewspaperResource? Newspaper { get; set; }
        public List<IssueResource>? Issues { get; set; }
        public List<Language> Languages { get; set; } = [];
        public QualityModel Quality { get; set; } = new(NzbDrone.Core.Qualities.Quality.Unknown);
        public List<CustomFormatResource> CustomFormats { get; set; } = [];
        public int CustomFormatScore { get; set; }
        public decimal Size { get; set; }
        public string? Title { get; set; }
        public decimal SizeLeft { get; set; }
        public TimeSpan? TimeLeft { get; set; }
        public DateTime? EstimatedCompletionTime { get; set; }
        public DateTime? Added { get; set; }
        public QueueStatus Status { get; set; }
        public TrackedDownloadStatus? TrackedDownloadStatus { get; set; }
        public TrackedDownloadState? TrackedDownloadState { get; set; }
        public List<TrackedDownloadStatusMessage>? StatusMessages { get; set; }
        public string? ErrorMessage { get; set; }
        public string? DownloadId { get; set; }
        public DownloadProtocol Protocol { get; set; }
        public string? DownloadClient { get; set; }
        public bool DownloadClientHasPostImportCategory { get; set; }
        public string? Indexer { get; set; }
        public string? OutputPath { get; set; }
        public int IssuesWithFilesCount { get; set; }
        public bool IsFullSeason { get; set; }
    }

    public static class QueueResourceMapper
    {
        public static QueueResource ToResource(this NzbDrone.Core.Queue.Queue model, bool includeNewspaper, bool includeIssues)
        {
            var customFormats = model.RemoteIssue?.CustomFormats;
            var customFormatScore = model.Newspaper?.QualityProfile?.Value?.CalculateCustomFormatScore(customFormats) ?? 0;

            return new QueueResource
            {
                Id = model.Id,
                NewspaperId = model.Newspaper?.Id,
                IssueIds = model.Issues?.Select(e => e.Id).ToList() ?? [],
                Seasons = model.Issues?
                    .GroupBy(e => e.SeasonNumber)
                    .OrderBy(g => g.Key)
                    .Select(g => new QueueSeasonResource
                    {
                        SeasonNumber = g.Key,
                        IssueCount = g.Count(),
                        IssuesWithFilesCount = g.Count(e => e.HasFile)
                    })
                    .ToList() ?? [],
                Newspaper = includeNewspaper && model.Newspaper != null ? model.Newspaper.ToResource() : null,
                Issues = includeIssues ? model.Issues?.ToResource() : null,
                Languages = model.Languages,
                Quality = model.Quality,
                CustomFormats = customFormats?.ToResource(false) ?? [],
                CustomFormatScore = customFormatScore,
                Size = model.Size,
                Title = model.Title,
                SizeLeft = model.SizeLeft,
                TimeLeft = model.TimeLeft,
                EstimatedCompletionTime = model.EstimatedCompletionTime,
                Added = model.Added,
                Status = model.Status,
                TrackedDownloadStatus = model.TrackedDownloadStatus,
                TrackedDownloadState = model.TrackedDownloadState,
                StatusMessages = model.StatusMessages,
                ErrorMessage = model.ErrorMessage,
                DownloadId = model.DownloadId,
                Protocol = model.Protocol,
                DownloadClient = model.DownloadClient,
                DownloadClientHasPostImportCategory = model.DownloadClientHasPostImportCategory,
                Indexer = model.Indexer,
                OutputPath = model.OutputPath,
                IssuesWithFilesCount = model.Issues?.Count(e => e.HasFile) ?? 0,
                IsFullSeason = model.RemoteIssue?.ParsedIssueInfo?.FullSeason ?? false
            };
        }

        public static List<QueueResource> ToResource(this IEnumerable<NzbDrone.Core.Queue.Queue> models, bool includeNewspaper, bool includeIssue)
        {
            return models.Select((m) => ToResource(m, includeNewspaper, includeIssue)).ToList();
        }
    }
}
