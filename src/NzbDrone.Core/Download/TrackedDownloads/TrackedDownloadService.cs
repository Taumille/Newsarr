using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.History;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Download.TrackedDownloads
{
    public interface ITrackedDownloadService
    {
        TrackedDownload Find(string downloadId);
        void StopTracking(string downloadId);
        void StopTracking(List<string> downloadIds);
        TrackedDownload TrackDownload(DownloadClientDefinition downloadClient, DownloadClientItem downloadItem);
        List<TrackedDownload> GetTrackedDownloads();
        void UpdateTrackable(List<TrackedDownload> trackedDownloads);
        void StopTrackingMissing(int downloadClientId, List<string> downloadIds);
    }

    public class TrackedDownloadService : ITrackedDownloadService,
                                          IHandle<IssueGrabbedEvent>,
                                          IHandle<IssueInfoRefreshedEvent>,
                                          IHandle<NewspaperAddedEvent>,
                                          IHandle<NewspaperEditedEvent>,
                                          IHandle<NewspaperBulkEditedEvent>,
                                          IHandle<NewspaperDeletedEvent>
    {
        private readonly IParsingService _parsingService;
        private readonly IHistoryService _historyService;
        private readonly INewspaperService _newspaperService;
        private readonly IDownloadHistoryService _downloadHistoryService;
        private readonly IRemoteIssueAggregationService _aggregationService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        private readonly ICached<TrackedDownload> _cache;

        public TrackedDownloadService(IParsingService parsingService,
                                      IHistoryService historyService,
                                      INewspaperService newspaperService,
                                      IDownloadHistoryService downloadHistoryService,
                                      IRemoteIssueAggregationService aggregationService,
                                      ICustomFormatCalculationService formatCalculator,
                                      IEventAggregator eventAggregator,
                                      ICacheManager cacheManager,
                                      Logger logger)
        {
            _parsingService = parsingService;
            _historyService = historyService;
            _newspaperService = newspaperService;
            _downloadHistoryService = downloadHistoryService;
            _aggregationService = aggregationService;
            _formatCalculator = formatCalculator;
            _eventAggregator = eventAggregator;
            _logger = logger;

            _cache = cacheManager.GetCache<TrackedDownload>(GetType());
        }

        public TrackedDownload Find(string downloadId)
        {
            return _cache.Find(downloadId);
        }

        public void StopTracking(string downloadId)
        {
            var trackedDownload = _cache.Find(downloadId);

            _cache.Remove(downloadId);
            _eventAggregator.PublishEvent(new TrackedDownloadsRemovedEvent(new List<TrackedDownload> { trackedDownload }));
        }

        public void StopTracking(List<string> downloadIds)
        {
            var trackedDownloads = new List<TrackedDownload>();

            foreach (var downloadId in downloadIds)
            {
                var trackedDownload = _cache.Find(downloadId);
                _cache.Remove(downloadId);
                trackedDownloads.Add(trackedDownload);
            }

            _eventAggregator.PublishEvent(new TrackedDownloadsRemovedEvent(trackedDownloads));
        }

        public TrackedDownload TrackDownload(DownloadClientDefinition downloadClient, DownloadClientItem downloadItem)
        {
            var existingItem = Find(downloadItem.DownloadId);

            if (existingItem != null && existingItem.State != TrackedDownloadState.Downloading)
            {
                LogItemChange(existingItem, existingItem.DownloadItem, downloadItem);

                existingItem.DownloadItem = downloadItem;
                existingItem.IsTrackable = true;

                return existingItem;
            }

            var trackedDownload = new TrackedDownload
            {
                DownloadClient = downloadClient.Id,
                DownloadItem = downloadItem,
                Protocol = downloadClient.Protocol,
                IsTrackable = true,
                HasNotifiedManualInteractionRequired = existingItem?.HasNotifiedManualInteractionRequired ?? false
            };

            try
            {
                var downloadHistory = _downloadHistoryService.GetLatestDownloadHistoryItem(downloadItem.DownloadId);

                if (downloadHistory != null)
                {
                    var state = GetStateFromHistory(downloadHistory.EventType);
                    trackedDownload.State = state;
                }

                var parsedIssueInfo = Parser.Parser.ParseTitle(trackedDownload.DownloadItem.Title);

                if (parsedIssueInfo != null)
                {
                    trackedDownload.RemoteIssue = downloadHistory is { EventType: DownloadHistoryEventType.DownloadImported }
                        ? _parsingService.Map(parsedIssueInfo, _newspaperService.GetNewspaper(downloadHistory.NewspaperId))
                        : _parsingService.Map(parsedIssueInfo, 0, 0, null, 0);
                }

                var historyItems = _historyService.FindByDownloadId(downloadItem.DownloadId)
                    .OrderByDescending(h => h.Date)
                    .ToList();

                if (historyItems.Any())
                {
                    var firstHistoryItem = historyItems.First();
                    var grabbedEvent = historyItems.FirstOrDefault(v => v.EventType == IssueHistoryEventType.Grabbed);

                    trackedDownload.Indexer = grabbedEvent?.Data?.GetValueOrDefault("indexer");
                    trackedDownload.Added = grabbedEvent?.Date;

                    if (parsedIssueInfo == null ||
                        trackedDownload.RemoteIssue?.Newspaper == null ||
                        trackedDownload.RemoteIssue.Issues.Empty())
                    {
                        // Try parsing the original source title and if that fails, try parsing it as a special
                        // TODO: Pass the TVDB ID and TVRage IDs in as well so we have a better chance for finding the item
                        parsedIssueInfo = Parser.Parser.ParseTitle(firstHistoryItem.SourceTitle) ??
                                            _parsingService.ParseSpecialIssueTitle(parsedIssueInfo, firstHistoryItem.SourceTitle, 0, 0, null, 0);

                        if (parsedIssueInfo != null)
                        {
                            trackedDownload.RemoteIssue = _parsingService.Map(parsedIssueInfo,
                                firstHistoryItem.NewspaperId,
                                historyItems.Where(v => v.EventType == IssueHistoryEventType.Grabbed)
                                    .Select(h => h.IssueId).Distinct());
                        }
                    }

                    if (trackedDownload.RemoteIssue != null)
                    {
                        trackedDownload.RemoteIssue.Release ??= new ReleaseInfo();
                        trackedDownload.RemoteIssue.Release.Indexer = trackedDownload.Indexer;
                        trackedDownload.RemoteIssue.Release.Title = trackedDownload.RemoteIssue.ParsedIssueInfo?.ReleaseTitle;

                        if (Enum.TryParse(grabbedEvent?.Data?.GetValueOrDefault("indexerFlags"), true, out IndexerFlags flags))
                        {
                            trackedDownload.RemoteIssue.Release.IndexerFlags = flags;
                        }

                        if (downloadHistory != null)
                        {
                            trackedDownload.RemoteIssue.Release.IndexerId = downloadHistory.IndexerId;
                        }
                    }
                }

                if (trackedDownload.RemoteIssue != null)
                {
                    _aggregationService.Augment(trackedDownload.RemoteIssue);

                    // Calculate custom formats
                    trackedDownload.RemoteIssue.CustomFormats = _formatCalculator.ParseCustomFormat(trackedDownload.RemoteIssue, downloadItem.TotalSize);
                }

                WarnIfAmbiguous(trackedDownload);

                // Track it so it can be displayed in the queue even though we can't determine which newspaper it is for
                if (trackedDownload.RemoteIssue == null)
                {
                    _logger.Trace("No Issue found for download '{0}'", trackedDownload.DownloadItem.Title);
                }
            }
            catch (Exception e)
            {
                _logger.Debug(e, "Failed to find issue for " + downloadItem.Title);

                trackedDownload.Warn("Unable to parse issues from title");
            }

            LogItemChange(trackedDownload, existingItem?.DownloadItem, trackedDownload.DownloadItem);

            _cache.Set(trackedDownload.DownloadItem.DownloadId, trackedDownload);
            return trackedDownload;
        }

        public List<TrackedDownload> GetTrackedDownloads()
        {
            return _cache.Values.ToList();
        }

        public void UpdateTrackable(List<TrackedDownload> trackedDownloads)
        {
            var untrackable = GetTrackedDownloads().ExceptBy(t => t.DownloadItem.DownloadId, trackedDownloads, t => t.DownloadItem.DownloadId, StringComparer.CurrentCulture).ToList();

            foreach (var trackedDownload in untrackable)
            {
                trackedDownload.IsTrackable = false;
            }
        }

        public void StopTrackingMissing(int downloadClientId, List<string> downloadIds)
        {
            var present = downloadIds.ToHashSet();
            var missing = GetTrackedDownloads().Where(t => t.DownloadClient == downloadClientId && !present.Contains(t.DownloadItem.DownloadId));

            foreach (var trackedDownload in missing)
            {
                _cache.Remove(trackedDownload.DownloadItem.DownloadId);
            }
        }

        private void LogItemChange(TrackedDownload trackedDownload, DownloadClientItem existingItem, DownloadClientItem downloadItem)
        {
            if (existingItem == null ||
                existingItem.Status != downloadItem.Status ||
                existingItem.CanBeRemoved != downloadItem.CanBeRemoved ||
                existingItem.CanMoveFiles != downloadItem.CanMoveFiles)
            {
                _logger.Debug("Tracking '{0}:{1}': ClientState={2}{3} NewsarrStage={4} Issue='{5}' OutputPath={6}.",
                    downloadItem.DownloadClientInfo.Name,
                    downloadItem.Title,
                    downloadItem.Status,
                    downloadItem.CanBeRemoved ? "" : downloadItem.CanMoveFiles ? " (busy)" : " (readonly)",
                    trackedDownload.State,
                    trackedDownload.RemoteIssue?.ParsedIssueInfo,
                    downloadItem.OutputPath);
            }
        }

        private void UpdateCachedItem(TrackedDownload trackedDownload)
        {
            var parsedIssueInfo = Parser.Parser.ParseTitle(trackedDownload.DownloadItem.Title);

            trackedDownload.RemoteIssue = parsedIssueInfo == null ? null : _parsingService.Map(parsedIssueInfo, 0, 0, null, 0);

            _aggregationService.Augment(trackedDownload.RemoteIssue);

            WarnIfAmbiguous(trackedDownload);
        }

        private static void WarnIfAmbiguous(TrackedDownload trackedDownload)
        {
            if (trackedDownload.RemoteIssue is { Newspaper: null } && trackedDownload.RemoteIssue.AmbiguousNewspaper.IsAmbiguous())
            {
                trackedDownload.Warn("Unable to import automatically. {0}", trackedDownload.RemoteIssue.AmbiguousNewspaper.ToAmbiguousNewspaperMessage());
            }
        }

        private static TrackedDownloadState GetStateFromHistory(DownloadHistoryEventType eventType)
        {
            switch (eventType)
            {
                case DownloadHistoryEventType.DownloadImported:
                    return TrackedDownloadState.Imported;
                case DownloadHistoryEventType.DownloadFailed:
                    return TrackedDownloadState.Failed;
                case DownloadHistoryEventType.DownloadIgnored:
                    return TrackedDownloadState.Ignored;
                default:
                    return TrackedDownloadState.Downloading;
            }
        }

        public void Handle(IssueGrabbedEvent message)
        {
            if (message.DownloadId.IsNullOrWhiteSpace())
            {
                return;
            }

            var trackedDownload = _cache.Find(message.DownloadId);

            if (trackedDownload is { State: TrackedDownloadState.Imported or
                                            TrackedDownloadState.Failed or
                                            TrackedDownloadState.Ignored })
            {
                _cache.Remove(message.DownloadId);
            }
        }

        public void Handle(IssueInfoRefreshedEvent message)
        {
            var removedIssueIds = message.Removed.Select(e => e.Id).ToHashSet();

            var cachedItems = _cache.Values.Where(t =>
                                        t.RemoteIssue?.Issues != null &&
                                        t.RemoteIssue.Issues.Any(e => removedIssueIds.Contains(e.Id)))
                                    .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(NewspaperAddedEvent message)
        {
            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteIssue?.Newspaper == null ||
                    message.Newspaper?.TvdbId == t.RemoteIssue.Newspaper.TvdbId ||
                    SharesTitle(t.RemoteIssue, message.Newspaper))
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(NewspaperEditedEvent message)
        {
            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteIssue?.Newspaper != null &&
                    t.RemoteIssue.Newspaper.Id == message.Newspaper?.Id)
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(NewspaperBulkEditedEvent message)
        {
            var newspaperIds = message.Newspaper.Select(s => s.Id).ToHashSet();

            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteIssue?.Newspaper != null &&
                    newspaperIds.Contains(t.RemoteIssue.Newspaper.Id))
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        public void Handle(NewspaperDeletedEvent message)
        {
            var newspaperIds = message.Newspaper.Select(s => s.Id).ToHashSet();

            var cachedItems = _cache.Values
                .Where(t =>
                    t.RemoteIssue != null &&
                    ((t.RemoteIssue.Newspaper != null && newspaperIds.Contains(t.RemoteIssue.Newspaper.Id)) ||
                     (t.RemoteIssue.AmbiguousNewspaper?.Any(a => newspaperIds.Contains(a.Id)) ?? false)))
                .ToList();

            if (cachedItems.Any())
            {
                cachedItems.ForEach(UpdateCachedItem);

                _eventAggregator.PublishEvent(new TrackedDownloadRefreshedEvent(GetTrackedDownloads()));
            }
        }

        private static bool SharesTitle(RemoteIssue remoteIssue, Newspaper newspaper)
        {
            var cleanTitle = remoteIssue.ParsedIssueInfo?.NewspaperTitle?.CleanNewspaperTitle();

            if (cleanTitle.IsNullOrWhiteSpace() || newspaper == null)
            {
                return false;
            }

            return cleanTitle == newspaper.CleanTitle || cleanTitle == newspaper.CleanOriginalTitle;
        }
    }
}
