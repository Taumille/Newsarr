using System;
using System.Collections.Generic;
using System.Linq;
using Newsarr.Api.V3.CustomFormats;
using Newsarr.Api.V3.Issues;
using Newsarr.Api.V3.Newspaper;
using Newsarr.Http.REST;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;

#pragma warning disable CS0612
namespace Newsarr.Api.V3.Queue
{
    public class QueueResource : RestResource
    {
        public int? NewspaperId { get; set; }
        public int? IssueId { get; set; }
        public int? SeasonNumber { get; set; }
        public NewspaperResource Newspaper { get; set; }
        public IssueResource Issue { get; set; }
        public List<Language> Languages { get; set; }
        public QualityModel Quality { get; set; }
        public List<CustomFormatResource> CustomFormats { get; set; }
        public int CustomFormatScore { get; set; }
        public decimal Size { get; set; }
        public string Title { get; set; }

        // Collides with existing properties due to case-insensitive deserialization
        // public decimal SizeLeft { get; set; }
        // public TimeSpan? TimeLeft { get; set; }

        public DateTime? EstimatedCompletionTime { get; set; }
        public DateTime? Added { get; set; }
        public QueueStatus Status { get; set; }
        public TrackedDownloadStatus? TrackedDownloadStatus { get; set; }
        public TrackedDownloadState? TrackedDownloadState { get; set; }
        public List<TrackedDownloadStatusMessage> StatusMessages { get; set; }
        public string ErrorMessage { get; set; }
        public string DownloadId { get; set; }
        public DownloadProtocol Protocol { get; set; }
        public string DownloadClient { get; set; }
        public bool DownloadClientHasPostImportCategory { get; set; }
        public string Indexer { get; set; }
        public string OutputPath { get; set; }
        public bool IssueHasFile { get; set; }

        [Obsolete("Will be replaced by SizeLeft")]
        public decimal Sizeleft { get; set; }

        [Obsolete("Will be replaced by TimeLeft")]
        public TimeSpan? Timeleft { get; set; }
    }

    public static class QueueResourceMapper
    {
        public static QueueResource ToResource(this NzbDrone.Core.Queue.Queue model, bool includeNewspaper, bool includeIssue)
        {
            if (model == null)
            {
                return null;
            }

            var customFormats = model.RemoteIssue?.CustomFormats;
            var customFormatScore = model.Newspaper?.QualityProfile?.Value?.CalculateCustomFormatScore(customFormats) ?? 0;

            return new QueueResource
            {
                Id = model.Id,
                NewspaperId = model.Newspaper?.Id,
                IssueId = model.Issue?.Id,
                SeasonNumber = model.Issue?.SeasonNumber,
                Newspaper = includeNewspaper && model.Newspaper != null ? model.Newspaper.ToResource() : null,
                Issue = includeIssue && model.Issue != null ? model.Issue.ToResource() : null,
                Languages = model.Languages,
                Quality = model.Quality,
                CustomFormats = customFormats?.ToResource(false),
                CustomFormatScore = customFormatScore,
                Size = model.Size,
                Title = model.Title,

                // Collides with existing properties due to case-insensitive deserialization
                // SizeLeft = model.SizeLeft,
                // TimeLeft = model.TimeLeft,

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
                IssueHasFile = model.Issue?.HasFile ?? false,

                #pragma warning disable CS0618
                Sizeleft = model.SizeLeft,
                Timeleft = model.TimeLeft,
                #pragma warning restore CS0618
            };
        }

        public static List<QueueResource> ToResource(this IEnumerable<NzbDrone.Core.Queue.Queue> models, bool includeNewspaper, bool includeIssue)
        {
            return models.Select((m) => ToResource(m, includeNewspaper, includeIssue)).ToList();
        }
    }
}
#pragma warning restore CS0612
