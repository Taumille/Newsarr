using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;
using NzbDrone.Core.Update.History.Events;

namespace NzbDrone.Core.Notifications
{
    public class NotificationService
        : IHandle<IssueGrabbedEvent>,
          IHandle<IssueImportedEvent>,
          IHandle<DownloadCompletedEvent>,
          IHandle<UntrackedDownloadCompletedEvent>,
          IHandle<NewspaperRenamedEvent>,
          IHandle<NewspaperAddCompletedEvent>,
          IHandle<NewspaperDeletedEvent>,
          IHandle<IssueFileDeletedEvent>,
          IHandle<HealthCheckFailedEvent>,
          IHandle<HealthCheckRestoredEvent>,
          IHandle<UpdateInstalledEvent>,
          IHandle<ManualInteractionRequiredEvent>,
          IHandleAsync<DeleteCompletedEvent>,
          IHandleAsync<DownloadsProcessedEvent>,
          IHandleAsync<RenameCompletedEvent>,
          IHandleAsync<HealthCheckCompleteEvent>
    {
        private readonly INotificationFactory _notificationFactory;
        private readonly INotificationStatusService _notificationStatusService;
        private readonly Logger _logger;

        public NotificationService(INotificationFactory notificationFactory, INotificationStatusService notificationStatusService, Logger logger)
        {
            _notificationFactory = notificationFactory;
            _notificationStatusService = notificationStatusService;
            _logger = logger;
        }

        private string GetMessage(Newspaper newspaper, List<Issue> issues, QualityModel quality)
        {
            var qualityString = GetQualityString(newspaper, quality);

            if (issues.Empty())
            {
                return $"{newspaper.Title} - [{qualityString}]";
            }

            if (newspaper.NewspaperType == NewspaperTypes.Daily)
            {
                var issue = issues.First();

                return $"{newspaper.Title} - {issue.AirDate} - {issue.Title} [{qualityString}]";
            }

            if (issues.Select(e => e.SeasonNumber).Distinct().Count() > 1)
            {
                return GetFullSeasonMessage(newspaper, issues, quality);
            }

            var issueNumbers = string.Concat(issues.Select(e => $"x{e.IssueNumber:00}"));

            var issueTitles = string.Join(" + ", issues.Select(e => e.Title));

            return $"{newspaper.Title} - {issues.First().SeasonNumber}{issueNumbers} - {issueTitles} [{qualityString}]";
        }

        private string GetFullSeasonMessage(Newspaper newspaper, List<Issue> issues, QualityModel quality)
        {
            var qualityString = GetQualityString(newspaper, quality);

            return $"{newspaper.Title} - {SeasonNumbersFormatter.Format(issues.Select(e => e.SeasonNumber))} [{qualityString}]";
        }

        private string GetQualityString(Newspaper newspaper, QualityModel quality)
        {
            var qualityString = quality.Quality.ToString();

            if (quality.Revision.Version > 1)
            {
                if (newspaper.NewspaperType == NewspaperTypes.Anime)
                {
                    qualityString += " v" + quality.Revision.Version;
                }
                else
                {
                    qualityString += " Proper";
                }
            }

            return qualityString;
        }

        private bool ShouldHandleNewspaper(ProviderDefinition definition, Newspaper newspaper)
        {
            if (definition.Tags.Empty())
            {
                _logger.Debug("No tags set for this notification.");
                return true;
            }

            if (newspaper == null)
            {
                _logger.Debug("{0} has tags but the newspaper is unknown. Notification will not be sent", definition.Name);
                return false;
            }

            if (definition.Tags.Intersect(newspaper.Tags).Any())
            {
                _logger.Debug("Notification and newspaper have one or more intersecting tags.");
                return true;
            }

            _logger.Debug("{0} does not have any intersecting tags with {1}. Notification will not be sent.", definition.Name, newspaper.Title);
            return false;
        }

        private bool ShouldHandleHealthFailure(HealthCheck.HealthCheck healthCheck, bool includeWarnings)
        {
            if (healthCheck.Type == HealthCheckResult.Error)
            {
                return true;
            }

            if (healthCheck.Type == HealthCheckResult.Warning && includeWarnings)
            {
                return true;
            }

            return false;
        }

        public void Handle(IssueGrabbedEvent message)
        {
            var grabMessage = new GrabMessage
            {
                Message = GetMessage(message.Issue.Newspaper, message.Issue.Issues, message.Issue.ParsedIssueInfo.Quality),
                Newspaper = message.Issue.Newspaper,
                Quality = message.Issue.ParsedIssueInfo.Quality,
                Issue = message.Issue,
                DownloadClientType = message.DownloadClient,
                DownloadClientName = message.DownloadClientName,
                DownloadId = message.DownloadId
            };

            foreach (var notification in _notificationFactory.OnGrabEnabled())
            {
                try
                {
                    if (!ShouldHandleNewspaper(notification.Definition, message.Issue.Newspaper))
                    {
                        continue;
                    }

                    notification.OnGrab(grabMessage);
                    _notificationStatusService.RecordSuccess(notification.Definition.Id);
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Error(ex, "Unable to send OnGrab notification to {0}", notification.Definition.Name);
                }
            }
        }

        public void Handle(IssueImportedEvent message)
        {
            if (!message.NewDownload)
            {
                return;
            }

            var downloadMessage = new DownloadMessage
            {
                Message = GetMessage(message.IssueInfo.Newspaper, message.IssueInfo.Issues, message.IssueInfo.Quality),
                Newspaper = message.IssueInfo.Newspaper,
                IssueInfo = message.IssueInfo,
                IssueFile = message.ImportedIssue,
                OldFiles = message.OldFiles,
                SourcePath = message.IssueInfo.Path,
                DownloadClientInfo = message.DownloadClientInfo,
                DownloadId = message.DownloadId,
                Release = message.IssueInfo.Release
            };

            foreach (var notification in _notificationFactory.OnDownloadEnabled())
            {
                try
                {
                    if (ShouldHandleNewspaper(notification.Definition, message.IssueInfo.Newspaper))
                    {
                        if (downloadMessage.OldFiles.Empty() || ((NotificationDefinition)notification.Definition).OnUpgrade)
                        {
                            notification.OnDownload(downloadMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnDownload notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(DownloadCompletedEvent message)
        {
            var newspaper = message.Newspaper;
            var issues = message.Issues;
            var parsedIssueInfo = message.TrackedDownload.RemoteIssue.ParsedIssueInfo;

            var downloadMessage = new ImportCompleteMessage
            {
                Message = parsedIssueInfo.FullSeason
                    ? GetFullSeasonMessage(newspaper, issues, parsedIssueInfo.Quality)
                    : GetMessage(newspaper, issues, parsedIssueInfo.Quality),
                Newspaper = newspaper,
                Issues = issues,
                IssueFiles = message.IssueFiles,
                DownloadClientInfo = message.TrackedDownload.DownloadItem.DownloadClientInfo,
                DownloadId = message.TrackedDownload.DownloadItem.DownloadId,
                Release = message.Release,
                SourcePath = message.TrackedDownload.DownloadItem.OutputPath.FullPath,
                DestinationPath = message.IssueFiles.Select(e => Path.Join(newspaper.Path, e.RelativePath)).ToList().GetLongestCommonPath(),
                ReleaseGroup = parsedIssueInfo.ReleaseGroup,
                ReleaseQuality = parsedIssueInfo.Quality
            };

            foreach (var notification in _notificationFactory.OnImportCompleteEnabled())
            {
                try
                {
                    if (ShouldHandleNewspaper(notification.Definition, newspaper))
                    {
                        if (((NotificationDefinition)notification.Definition).OnImportComplete)
                        {
                            notification.OnImportComplete(downloadMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnImportComplete notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(UntrackedDownloadCompletedEvent message)
        {
            var newspaper = message.Newspaper;
            var issues = message.Issues;
            var parsedIssueInfo = message.ParsedIssueInfo;

            var downloadMessage = new ImportCompleteMessage
            {
                Message = parsedIssueInfo.FullSeason
                    ? GetFullSeasonMessage(newspaper, issues, parsedIssueInfo.Quality)
                    : GetMessage(newspaper, issues, parsedIssueInfo.Quality),
                Newspaper = newspaper,
                Issues = issues,
                IssueFiles = message.IssueFiles,
                SourcePath = message.SourcePath,
                SourceTitle = parsedIssueInfo.ReleaseTitle,
                DestinationPath = message.IssueFiles.Select(e => Path.Join(newspaper.Path, e.RelativePath)).ToList().GetLongestCommonPath(),
                ReleaseGroup = parsedIssueInfo.ReleaseGroup,
                ReleaseQuality = parsedIssueInfo.Quality
            };

            foreach (var notification in _notificationFactory.OnImportCompleteEnabled())
            {
                try
                {
                    if (ShouldHandleNewspaper(notification.Definition, newspaper))
                    {
                        if (((NotificationDefinition)notification.Definition).OnImportComplete)
                        {
                            notification.OnImportComplete(downloadMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnImportComplete notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(NewspaperRenamedEvent message)
        {
            foreach (var notification in _notificationFactory.OnRenameEnabled())
            {
                try
                {
                    if (ShouldHandleNewspaper(notification.Definition, message.Newspaper))
                    {
                        notification.OnRename(message.Newspaper, message.RenamedFiles);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnRename notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(UpdateInstalledEvent message)
        {
            var updateMessage = new ApplicationUpdateMessage();
            updateMessage.Message = $"Newsarr updated from {message.PreviousVerison.ToString()} to {message.NewVersion.ToString()}";
            updateMessage.PreviousVersion = message.PreviousVerison;
            updateMessage.NewVersion = message.NewVersion;

            foreach (var notification in _notificationFactory.OnApplicationUpdateEnabled())
            {
                try
                {
                    notification.OnApplicationUpdate(updateMessage);
                    _notificationStatusService.RecordSuccess(notification.Definition.Id);
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnApplicationUpdate notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(ManualInteractionRequiredEvent message)
        {
            var newspaper = message.Issue?.Newspaper;
            var mess = "";

            if (newspaper != null)
            {
                mess = GetMessage(newspaper, message.Issue.Issues, message.Issue.ParsedIssueInfo.Quality);
            }

            if (mess.IsNullOrWhiteSpace() && message.TrackedDownload.DownloadItem != null)
            {
                mess = message.TrackedDownload.DownloadItem.Title;
            }

            if (mess.IsNullOrWhiteSpace())
            {
                return;
            }

            var manualInteractionMessage = new ManualInteractionRequiredMessage
            {
                Message = mess,
                Newspaper = newspaper,
                Quality = message.Issue?.ParsedIssueInfo?.Quality,
                Issue = message.Issue,
                TrackedDownload = message.TrackedDownload,
                DownloadClientInfo = message.TrackedDownload.DownloadItem?.DownloadClientInfo,
                DownloadId = message.TrackedDownload.DownloadItem?.DownloadId,
                Release = message.Release
            };

            foreach (var notification in _notificationFactory.OnManualInteractionEnabled())
            {
                try
                {
                    if (!ShouldHandleNewspaper(notification.Definition, message.Issue?.Newspaper))
                    {
                        continue;
                    }

                    notification.OnManualInteractionRequired(manualInteractionMessage);
                    _notificationStatusService.RecordSuccess(notification.Definition.Id);
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Error(ex, "Unable to send OnManualInteractionRequired notification to {0}", notification.Definition.Name);
                }
            }
        }

        public void Handle(IssueFileDeletedEvent message)
        {
            if (message.IssueFile.Issues.Value.Empty())
            {
                _logger.Trace("Skipping notification for deleted file without an issue (issue metadata was removed)");

                return;
            }

            var deleteMessage = new IssueDeleteMessage();
            deleteMessage.Message = GetMessage(message.IssueFile.Newspaper, message.IssueFile.Issues, message.IssueFile.Quality);
            deleteMessage.Newspaper = message.IssueFile.Newspaper;
            deleteMessage.IssueFile = message.IssueFile;
            deleteMessage.Reason = message.Reason;

            foreach (var notification in _notificationFactory.OnIssueFileDeleteEnabled())
            {
                try
                {
                    if (message.Reason != MediaFiles.DeleteMediaFileReason.Upgrade || ((NotificationDefinition)notification.Definition).OnIssueFileDeleteForUpgrade)
                    {
                        if (ShouldHandleNewspaper(notification.Definition, deleteMessage.IssueFile.Newspaper))
                        {
                            notification.OnIssueFileDelete(deleteMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnIssueFileDelete notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(NewspaperAddCompletedEvent message)
        {
            var newspaper = message.Newspaper;
            var addMessage = new NewspaperAddMessage
            {
                Newspaper = newspaper,
                Message = newspaper.Title
            };

            foreach (var notification in _notificationFactory.OnNewspaperAddEnabled())
            {
                try
                {
                    if (ShouldHandleNewspaper(notification.Definition, newspaper))
                    {
                        notification.OnNewspaperAdd(addMessage);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnNewspaperAdd notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(NewspaperDeletedEvent message)
        {
            foreach (var newspaper in message.Newspaper)
            {
                var deleteMessage = new NewspaperDeleteMessage(newspaper, message.DeleteFiles);

                foreach (var notification in _notificationFactory.OnNewspaperDeleteEnabled())
                {
                    try
                    {
                        if (ShouldHandleNewspaper(notification.Definition, deleteMessage.Newspaper))
                        {
                            notification.OnNewspaperDelete(deleteMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                    catch (Exception ex)
                    {
                        _notificationStatusService.RecordFailure(notification.Definition.Id);
                        _logger.Warn(ex, "Unable to send OnNewspaperDelete notification to: " + notification.Definition.Name);
                    }
                }
            }
        }

        public void Handle(HealthCheckFailedEvent message)
        {
            // Don't send health check notifications during the start up grace period,
            // once that duration expires they they'll be retested and fired off if necessary.

            if (message.IsInStartupGracePeriod)
            {
                return;
            }

            foreach (var notification in _notificationFactory.OnHealthIssueEnabled())
            {
                try
                {
                    if (ShouldHandleHealthFailure(message.HealthCheck, ((NotificationDefinition)notification.Definition).IncludeHealthWarnings))
                    {
                        notification.OnHealthIssue(message.HealthCheck);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnHealthIssue notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(HealthCheckRestoredEvent message)
        {
            if (message.IsInStartupGracePeriod)
            {
                return;
            }

            foreach (var notification in _notificationFactory.OnHealthRestoredEnabled())
            {
                try
                {
                    if (ShouldHandleHealthFailure(message.PreviousCheck, ((NotificationDefinition)notification.Definition).IncludeHealthWarnings))
                    {
                        notification.OnHealthRestored(message.PreviousCheck);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnHealthRestored notification to: " + notification.Definition.Name);
                }
            }
        }

        public void HandleAsync(DeleteCompletedEvent message)
        {
            ProcessQueue();
        }

        public void HandleAsync(DownloadsProcessedEvent message)
        {
            ProcessQueue();
        }

        public void HandleAsync(RenameCompletedEvent message)
        {
            ProcessQueue();
        }

        public void HandleAsync(HealthCheckCompleteEvent message)
        {
            ProcessQueue();
        }

        private void ProcessQueue()
        {
            foreach (var notification in _notificationFactory.GetAvailableProviders())
            {
                try
                {
                    notification.ProcessQueue();
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to process notification queue for " + notification.Definition.Name);
                }
            }
        }
    }
}
