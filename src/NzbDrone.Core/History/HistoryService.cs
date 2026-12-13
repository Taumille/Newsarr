using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.History
{
    public interface IHistoryService
    {
        PagingSpec<IssueHistory> Paged(PagingSpec<IssueHistory> pagingSpec, int[] languages, int[] qualities);
        IssueHistory MostRecentForIssue(int issueId);
        List<IssueHistory> FindByIssueId(int issueId);
        IssueHistory MostRecentForDownloadId(string downloadId);
        IssueHistory Get(int historyId);
        List<IssueHistory> GetByNewspaper(int newspaperId, IssueHistoryEventType? eventType);
        List<IssueHistory> GetBySeason(int newspaperId, int seasonNumber, IssueHistoryEventType? eventType);
        List<IssueHistory> GetByIssue(int issueId, IssueHistoryEventType? eventType);
        List<IssueHistory> Find(string downloadId, IssueHistoryEventType eventType);
        List<IssueHistory> FindByDownloadId(string downloadId);
        string FindDownloadId(IssueImportedEvent trackedDownload);
        List<IssueHistory> Since(DateTime date, IssueHistoryEventType? eventType);
    }

    public class HistoryService : IHistoryService,
                                  IHandle<IssueGrabbedEvent>,
                                  IHandle<IssueImportedEvent>,
                                  IHandle<DownloadFailedEvent>,
                                  IHandle<IssueFileDeletedEvent>,
                                  IHandle<IssueFileRenamedEvent>,
                                  IHandle<NewspaperDeletedEvent>,
                                  IHandle<DownloadIgnoredEvent>
    {
        private readonly IHistoryRepository _historyRepository;
        private readonly Logger _logger;

        public HistoryService(IHistoryRepository historyRepository, Logger logger)
        {
            _historyRepository = historyRepository;
            _logger = logger;
        }

        public PagingSpec<IssueHistory> Paged(PagingSpec<IssueHistory> pagingSpec, int[] languages, int[] qualities)
        {
            return _historyRepository.GetPaged(pagingSpec, languages, qualities);
        }

        public IssueHistory MostRecentForIssue(int issueId)
        {
            return _historyRepository.MostRecentForIssue(issueId);
        }

        public List<IssueHistory> FindByIssueId(int issueId)
        {
            return _historyRepository.FindByIssueId(issueId);
        }

        public IssueHistory MostRecentForDownloadId(string downloadId)
        {
            return _historyRepository.MostRecentForDownloadId(downloadId);
        }

        public IssueHistory Get(int historyId)
        {
            return _historyRepository.Get(historyId);
        }

        public List<IssueHistory> GetByNewspaper(int newspaperId, IssueHistoryEventType? eventType)
        {
            return _historyRepository.GetByNewspaper(newspaperId, eventType);
        }

        public List<IssueHistory> GetBySeason(int newspaperId, int seasonNumber, IssueHistoryEventType? eventType)
        {
            return _historyRepository.GetBySeason(newspaperId, seasonNumber, eventType);
        }

        public List<IssueHistory> GetByIssue(int issueId, IssueHistoryEventType? eventType)
        {
            return _historyRepository.GetByIssue(issueId, eventType);
        }

        public List<IssueHistory> Find(string downloadId, IssueHistoryEventType eventType)
        {
            return _historyRepository.FindByDownloadId(downloadId).Where(c => c.EventType == eventType).ToList();
        }

        public List<IssueHistory> FindByDownloadId(string downloadId)
        {
            return _historyRepository.FindByDownloadId(downloadId);
        }

        public string FindDownloadId(IssueImportedEvent trackedDownload)
        {
            _logger.Debug("Trying to find downloadId for {0} from history", trackedDownload.ImportedIssue.Path);

            var issueIds = trackedDownload.IssueInfo.Issues.Select(c => c.Id).ToList();
            var allHistory = _historyRepository.FindDownloadHistory(trackedDownload.IssueInfo.Newspaper.Id, trackedDownload.ImportedIssue.Quality);

            // Find download related items for these issues
            var issuesHistory = allHistory.Where(h => issueIds.Contains(h.IssueId)).ToList();

            var processedDownloadId = issuesHistory
                .Where(c => c.EventType != IssueHistoryEventType.Grabbed && c.DownloadId != null)
                .Select(c => c.DownloadId);

            var stillDownloading = issuesHistory.Where(c => c.EventType == IssueHistoryEventType.Grabbed && !processedDownloadId.Contains(c.DownloadId)).ToList();

            string downloadId = null;

            if (stillDownloading.Any())
            {
                foreach (var matchingHistory in trackedDownload.IssueInfo.Issues.Select(e => stillDownloading.Where(c => c.IssueId == e.Id).ToList()))
                {
                    if (matchingHistory.Count != 1)
                    {
                        return null;
                    }

                    var newDownloadId = matchingHistory.Single().DownloadId;

                    if (downloadId == null || downloadId == newDownloadId)
                    {
                        downloadId = newDownloadId;
                    }
                    else
                    {
                        return null;
                    }
                }
            }

            return downloadId;
        }

        public void Handle(IssueGrabbedEvent message)
        {
            foreach (var issue in message.Issue.Issues)
            {
                var history = new IssueHistory
                {
                    EventType = IssueHistoryEventType.Grabbed,
                    Date = DateTime.UtcNow,
                    Quality = message.Issue.ParsedIssueInfo.Quality,
                    SourceTitle = message.Issue.Release.Title,
                    NewspaperId = issue.NewspaperId,
                    IssueId = issue.Id,
                    DownloadId = message.DownloadId,
                    Languages = message.Issue.Languages,
                };

                history.Data.Add("Indexer", message.Issue.Release.Indexer);
                history.Data.Add("NzbInfoUrl", message.Issue.Release.InfoUrl);
                history.Data.Add("ReleaseGroup", message.Issue.ParsedIssueInfo.ReleaseGroup);
                history.Data.Add("Age", message.Issue.Release.Age.ToString());
                history.Data.Add("AgeHours", message.Issue.Release.AgeHours.ToString());
                history.Data.Add("AgeMinutes", message.Issue.Release.AgeMinutes.ToString());
                history.Data.Add("PublishedDate", message.Issue.Release.PublishDate.ToUniversalTime().ToString("s") + "Z");
                history.Data.Add("DownloadClient", message.DownloadClient);
                history.Data.Add("DownloadClientName", message.DownloadClientName);
                history.Data.Add("Size", message.Issue.Release.Size.ToString());
                history.Data.Add("DownloadUrl", message.Issue.Release.DownloadUrl);
                history.Data.Add("Guid", message.Issue.Release.Guid);
                history.Data.Add("TvdbId", message.Issue.Release.TvdbId.ToString());
                history.Data.Add("TvRageId", message.Issue.Release.TvRageId.ToString());
                history.Data.Add("ImdbId", message.Issue.Release.ImdbId);
                history.Data.Add("Protocol", ((int)message.Issue.Release.DownloadProtocol).ToString());
                history.Data.Add("CustomFormatScore", message.Issue.CustomFormatScore.ToString());
                history.Data.Add("NewspaperMatchType", message.Issue.NewspaperMatchType.ToString());
                history.Data.Add("ReleaseSource", message.Issue.ReleaseSource.ToString());
                history.Data.Add("IndexerFlags", message.Issue.Release.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.Issue.ParsedIssueInfo.ReleaseType.ToString());

                if (!message.Issue.ParsedIssueInfo.ReleaseHash.IsNullOrWhiteSpace())
                {
                    history.Data.Add("ReleaseHash", message.Issue.ParsedIssueInfo.ReleaseHash);
                }

                if (message.Issue.Release is TorrentInfo torrentRelease)
                {
                    history.Data.Add("TorrentInfoHash", torrentRelease.InfoHash);
                }

                _historyRepository.Insert(history);
            }
        }

        public void Handle(IssueImportedEvent message)
        {
            if (!message.NewDownload)
            {
                return;
            }

            var downloadId = message.DownloadId;

            if (downloadId.IsNullOrWhiteSpace())
            {
                downloadId = FindDownloadId(message);
            }

            foreach (var issue in message.IssueInfo.Issues)
            {
                var history = new IssueHistory
                {
                    EventType = IssueHistoryEventType.DownloadFolderImported,
                    Date = DateTime.UtcNow,
                    Quality = message.IssueInfo.Quality,
                    SourceTitle = message.ImportedIssue.SceneName ?? Path.GetFileNameWithoutExtension(message.IssueInfo.Path),
                    NewspaperId = message.ImportedIssue.NewspaperId,
                    IssueId = issue.Id,
                    DownloadId = downloadId,
                    Languages = message.IssueInfo.Languages
                };

                history.Data.Add("FileId", message.ImportedIssue.Id.ToString());
                history.Data.Add("DroppedPath", message.IssueInfo.Path);
                history.Data.Add("ImportedPath", Path.Combine(message.IssueInfo.Newspaper.Path, message.ImportedIssue.RelativePath));
                history.Data.Add("DownloadClient", message.DownloadClientInfo?.Type);
                history.Data.Add("DownloadClientName", message.DownloadClientInfo?.Name);
                history.Data.Add("ReleaseGroup", message.IssueInfo.ReleaseGroup);
                history.Data.Add("CustomFormatScore", message.IssueInfo.CustomFormatScore.ToString());
                history.Data.Add("Size", message.IssueInfo.Size.ToString());
                history.Data.Add("IndexerFlags", message.ImportedIssue.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.ImportedIssue.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(DownloadFailedEvent message)
        {
            foreach (var issueId in message.IssueIds)
            {
                var history = new IssueHistory
                {
                    EventType = IssueHistoryEventType.DownloadFailed,
                    Date = DateTime.UtcNow,
                    Quality = message.Quality,
                    SourceTitle = message.SourceTitle,
                    NewspaperId = message.NewspaperId,
                    IssueId = issueId,
                    DownloadId = message.DownloadId,
                    Languages = message.Languages
                };

                history.Data.Add("DownloadClient", message.DownloadClient);
                history.Data.Add("DownloadClientName", message.TrackedDownload?.DownloadItem.DownloadClientInfo.Name);
                history.Data.Add("Message", message.Message);
                history.Data.Add("Source", message.Source);
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteIssue?.ParsedIssueInfo?.ReleaseGroup ?? message.Data.GetValueOrDefault(IssueHistory.RELEASE_GROUP));
                history.Data.Add("Size", message.TrackedDownload?.DownloadItem.TotalSize.ToString() ?? message.Data.GetValueOrDefault(IssueHistory.SIZE));
                history.Data.Add("Indexer", message.TrackedDownload?.RemoteIssue?.Release?.Indexer ?? message.Data.GetValueOrDefault(IssueHistory.INDEXER));

                _historyRepository.Insert(history);
            }
        }

        public void Handle(IssueFileDeletedEvent message)
        {
            if (message.Reason == DeleteMediaFileReason.NoLinkedIssues)
            {
                _logger.Debug("Removing issue file from DB as part of cleanup routine, not creating history event.");
                return;
            }
            else if (message.Reason == DeleteMediaFileReason.ManualOverride)
            {
                _logger.Debug("Removing issue file from DB as part of manual override of existing file, not creating history event.");
                return;
            }

            foreach (var issue in message.IssueFile.Issues.Value)
            {
                var history = new IssueHistory
                {
                    EventType = IssueHistoryEventType.IssueFileDeleted,
                    Date = DateTime.UtcNow,
                    Quality = message.IssueFile.Quality,
                    SourceTitle = message.IssueFile.Path,
                    NewspaperId = message.IssueFile.NewspaperId,
                    IssueId = issue.Id,
                    Languages = message.IssueFile.Languages
                };

                history.Data.Add("Reason", message.Reason.ToString());
                history.Data.Add("ReleaseGroup", message.IssueFile.ReleaseGroup);
                history.Data.Add("Size", message.IssueFile.Size.ToString());
                history.Data.Add("IndexerFlags", message.IssueFile.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.IssueFile.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(IssueFileRenamedEvent message)
        {
            var sourcePath = message.OriginalPath;
            var sourceRelativePath = message.Newspaper.Path.GetRelativePath(message.OriginalPath);
            var path = Path.Combine(message.Newspaper.Path, message.IssueFile.RelativePath);
            var relativePath = message.IssueFile.RelativePath;

            foreach (var issue in message.IssueFile.Issues.Value)
            {
                var history = new IssueHistory
                {
                    EventType = IssueHistoryEventType.IssueFileRenamed,
                    Date = DateTime.UtcNow,
                    Quality = message.IssueFile.Quality,
                    SourceTitle = message.OriginalPath,
                    NewspaperId = message.IssueFile.NewspaperId,
                    IssueId = issue.Id,
                    Languages = message.IssueFile.Languages
                };

                history.Data.Add("SourcePath", sourcePath);
                history.Data.Add("SourceRelativePath", sourceRelativePath);
                history.Data.Add("Path", path);
                history.Data.Add("RelativePath", relativePath);
                history.Data.Add("ReleaseGroup", message.IssueFile.ReleaseGroup);
                history.Data.Add("Size", message.IssueFile.Size.ToString());
                history.Data.Add("IndexerFlags", message.IssueFile.IndexerFlags.ToString());
                history.Data.Add("ReleaseType", message.IssueFile.ReleaseType.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(DownloadIgnoredEvent message)
        {
            var historyToAdd = new List<IssueHistory>();

            foreach (var issueId in message.IssueIds)
            {
                var history = new IssueHistory
                {
                    EventType = IssueHistoryEventType.DownloadIgnored,
                    Date = DateTime.UtcNow,
                    Quality = message.Quality,
                    SourceTitle = message.SourceTitle,
                    NewspaperId = message.NewspaperId,
                    IssueId = issueId,
                    DownloadId = message.DownloadId,
                    Languages = message.Languages
                };

                history.Data.Add("DownloadClient", message.DownloadClientInfo.Type);
                history.Data.Add("DownloadClientName", message.DownloadClientInfo.Name);
                history.Data.Add("Message", message.Message);
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteIssue?.ParsedIssueInfo?.ReleaseGroup);
                history.Data.Add("Size", message.TrackedDownload?.DownloadItem.TotalSize.ToString());
                history.Data.Add("Indexer", message.TrackedDownload?.RemoteIssue?.Release?.Indexer);
                history.Data.Add("ReleaseType", message.TrackedDownload?.RemoteIssue?.ParsedIssueInfo?.ReleaseType.ToString());

                historyToAdd.Add(history);
            }

            _historyRepository.InsertMany(historyToAdd);
        }

        public void Handle(NewspaperDeletedEvent message)
        {
            _historyRepository.DeleteForNewspaper(message.Newspaper.Select(m => m.Id).ToList());
        }

        public List<IssueHistory> Since(DateTime date, IssueHistoryEventType? eventType)
        {
            return _historyRepository.Since(date, eventType);
        }
    }
}
