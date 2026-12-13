using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tags;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.CustomScript
{
    public class CustomScript : NotificationBase<CustomScriptSettings>
    {
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IConfigService _configService;
        private readonly IDiskProvider _diskProvider;
        private readonly IProcessProvider _processProvider;
        private readonly ITagRepository _tagRepository;
        private readonly ILocalizationService _localizationService;
        private readonly Logger _logger;

        public CustomScript(IConfigFileProvider configFileProvider,
            IConfigService configService,
            IDiskProvider diskProvider,
            IProcessProvider processProvider,
            ITagRepository tagRepository,
            ILocalizationService localizationService,
            Logger logger)
        {
            _configFileProvider = configFileProvider;
            _configService = configService;
            _diskProvider = diskProvider;
            _processProvider = processProvider;
            _tagRepository = tagRepository;
            _localizationService = localizationService;
            _logger = logger;
        }

        public override string Name => _localizationService.GetLocalizedString("NotificationsCustomScriptSettingsName");

        public override string Link => "https://wiki.servarr.com/sonarr/settings#connections";

        public override ProviderMessage Message => new ProviderMessage(_localizationService.GetLocalizedString("NotificationsCustomScriptSettingsProviderMessage", new Dictionary<string, object> { { "eventTypeTest", "Test" } }), ProviderMessageType.Warning);

        public override void OnGrab(GrabMessage message)
        {
            var newspaper = message.Newspaper;
            var remoteIssue = message.Issue;
            var releaseGroup = remoteIssue.ParsedIssueInfo.ReleaseGroup;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Grab");
            AddNewspaperVariables(environmentVariables, newspaper);

            environmentVariables.Add("Newsarr_Release_IssueCount", remoteIssue.Issues.Count.ToString());
            environmentVariables.Add("Newsarr_Release_SeasonNumber", remoteIssue.Issues.First().SeasonNumber.ToString());
            environmentVariables.Add("Newsarr_Release_IssueNumbers", string.Join(",", remoteIssue.Issues.Select(e => e.IssueNumber)));
            environmentVariables.Add("Newsarr_Release_AbsoluteIssueNumbers", string.Join(",", remoteIssue.Issues.Select(e => e.AbsoluteIssueNumber)));
            environmentVariables.Add("Newsarr_Release_IssueAirDates", string.Join(",", remoteIssue.Issues.Select(e => e.AirDate)));
            environmentVariables.Add("Newsarr_Release_IssueAirDatesUtc", string.Join(",", remoteIssue.Issues.Select(e => e.AirDateUtc)));
            environmentVariables.Add("Newsarr_Release_IssueTitles", string.Join("|", remoteIssue.Issues.Select(e => e.Title)));
            environmentVariables.Add("Newsarr_Release_IssueOverviews", string.Join("|", remoteIssue.Issues.Select(e => e.Overview)));
            environmentVariables.Add("Newsarr_Release_FinaleTypes", string.Join("|", remoteIssue.Issues.Select(e => e.FinaleType)));
            environmentVariables.Add("Newsarr_Release_Title", remoteIssue.Release.Title);
            environmentVariables.Add("Newsarr_Release_Indexer", remoteIssue.Release.Indexer ?? string.Empty);
            environmentVariables.Add("Newsarr_Release_Size", remoteIssue.Release.Size.ToString());
            environmentVariables.Add("Newsarr_Release_Quality", remoteIssue.ParsedIssueInfo.Quality.Quality.Name);
            environmentVariables.Add("Newsarr_Release_QualityVersion", remoteIssue.ParsedIssueInfo.Quality.Revision.Version.ToString());
            environmentVariables.Add("Newsarr_Release_ReleaseGroup", releaseGroup ?? string.Empty);
            environmentVariables.Add("Newsarr_Release_IndexerFlags", remoteIssue.Release.IndexerFlags.ToString());
            environmentVariables.Add("Newsarr_Download_Client", message.DownloadClientName ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Client_Type", message.DownloadClientType ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Newsarr_Release_CustomFormat", string.Join("|", remoteIssue.CustomFormats));
            environmentVariables.Add("Newsarr_Release_CustomFormatScore", remoteIssue.CustomFormatScore.ToString());
            environmentVariables.Add("Newsarr_Release_ReleaseType", remoteIssue.ParsedIssueInfo.ReleaseType.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnDownload(DownloadMessage message)
        {
            var newspaper = message.Newspaper;
            var issueFile = message.IssueFile;
            var sourcePath = message.SourcePath;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Download");
            AddNewspaperVariables(environmentVariables, newspaper);

            environmentVariables.Add("Newsarr_IsUpgrade", message.OldFiles.Any().ToString());
            environmentVariables.Add("Newsarr_IssueFile_Id", issueFile.Id.ToString());
            environmentVariables.Add("Newsarr_IssueFile_IssueCount", issueFile.Issues.Value.Count.ToString());
            environmentVariables.Add("Newsarr_IssueFile_RelativePath", issueFile.RelativePath);
            environmentVariables.Add("Newsarr_IssueFile_Path", Path.Combine(newspaper.Path, issueFile.RelativePath));
            environmentVariables.Add("Newsarr_IssueFile_IssueIds", string.Join(",", issueFile.Issues.Value.Select(e => e.Id)));
            environmentVariables.Add("Newsarr_IssueFile_SeasonNumber", issueFile.SeasonNumber.ToString());
            environmentVariables.Add("Newsarr_IssueFile_IssueNumbers", string.Join(",", issueFile.Issues.Value.Select(e => e.IssueNumber)));
            environmentVariables.Add("Newsarr_IssueFile_IssueAirDates", string.Join(",", issueFile.Issues.Value.Select(e => e.AirDate)));
            environmentVariables.Add("Newsarr_IssueFile_IssueAirDatesUtc", string.Join(",", issueFile.Issues.Value.Select(e => e.AirDateUtc)));
            environmentVariables.Add("Newsarr_IssueFile_IssueTitles", string.Join("|", issueFile.Issues.Value.Select(e => e.Title)));
            environmentVariables.Add("Newsarr_IssueFile_IssueOverviews", string.Join("|", issueFile.Issues.Value.Select(e => e.Overview)));
            environmentVariables.Add("Newsarr_IssueFile_FinaleTypes", string.Join("|", issueFile.Issues.Value.Select(e => e.FinaleType)));
            environmentVariables.Add("Newsarr_IssueFile_Quality", issueFile.Quality.Quality.Name);
            environmentVariables.Add("Newsarr_IssueFile_QualityVersion", issueFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Newsarr_IssueFile_ReleaseGroup", issueFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Newsarr_IssueFile_SceneName", issueFile.SceneName ?? string.Empty);
            environmentVariables.Add("Newsarr_IssueFile_SourcePath", sourcePath);
            environmentVariables.Add("Newsarr_IssueFile_SourceFolder", Path.GetDirectoryName(sourcePath));
            environmentVariables.Add("Newsarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Newsarr_IssueFile_MediaInfo_AudioChannels", MediaInfoFormatter.FormatAudioChannels(issueFile.MediaInfo.PrimaryAudioStream).ToString());
            environmentVariables.Add("Newsarr_IssueFile_MediaInfo_AudioCodec", MediaInfoFormatter.FormatAudioCodec(issueFile.MediaInfo.PrimaryAudioStream, null));
            environmentVariables.Add("Newsarr_IssueFile_MediaInfo_AudioLanguages", issueFile.MediaInfo.AudioStreams?.Select(l => l.Language).Distinct().ConcatToString(" / "));
            environmentVariables.Add("Newsarr_IssueFile_MediaInfo_Languages", issueFile.MediaInfo.AudioStreams?.Select(l => l.Language).ConcatToString(" / "));
            environmentVariables.Add("Newsarr_IssueFile_MediaInfo_Height", issueFile.MediaInfo.Height.ToString());
            environmentVariables.Add("Newsarr_IssueFile_MediaInfo_Width", issueFile.MediaInfo.Width.ToString());
            environmentVariables.Add("Newsarr_IssueFile_MediaInfo_Subtitles", issueFile.MediaInfo.SubtitleStreams?.Select(l => l.Language).ConcatToString(" / "));
            environmentVariables.Add("Newsarr_IssueFile_MediaInfo_VideoCodec", MediaInfoFormatter.FormatVideoCodec(issueFile.MediaInfo, null));
            environmentVariables.Add("Newsarr_IssueFile_MediaInfo_VideoDynamicRangeType", MediaInfoFormatter.FormatVideoDynamicRangeType(issueFile.MediaInfo));
            environmentVariables.Add("Newsarr_IssueFile_CustomFormat", string.Join("|", message.IssueInfo.CustomFormats));
            environmentVariables.Add("Newsarr_IssueFile_CustomFormatScore", message.IssueInfo.CustomFormatScore.ToString());
            environmentVariables.Add("Newsarr_Release_Indexer", message.Release?.Indexer);
            environmentVariables.Add("Newsarr_Release_Size", message.Release?.Size.ToString());
            environmentVariables.Add("Newsarr_Release_Title", message.Release?.Title);
            environmentVariables.Add("Newsarr_Release_ReleaseType", message.Release?.ReleaseType.ToString() ?? string.Empty);

            if (message.OldFiles.Any())
            {
                environmentVariables.Add("Newsarr_DeletedRelativePaths", string.Join("|", message.OldFiles.Select(e => e.IssueFile.RelativePath)));
                environmentVariables.Add("Newsarr_DeletedPaths", string.Join("|", message.OldFiles.Select(e => Path.Combine(newspaper.Path, e.IssueFile.RelativePath))));
                environmentVariables.Add("Newsarr_DeletedDateAdded", string.Join("|", message.OldFiles.Select(e => e.IssueFile.DateAdded)));
                environmentVariables.Add("Newsarr_DeletedRecycleBinPaths", string.Join("|", message.OldFiles.Select(e => e.RecycleBinPath ?? string.Empty)));
            }

            ExecuteScript(environmentVariables);
        }

        public override void OnImportComplete(ImportCompleteMessage message)
        {
            var newspaper = message.Newspaper;
            var issues = message.Issues;
            var issueFiles = message.IssueFiles;
            var sourcePath = message.SourcePath;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Download");
            AddNewspaperVariables(environmentVariables, newspaper);

            environmentVariables.Add("Newsarr_IssueFile_Ids", string.Join("|", issueFiles.Select(f => f.Id)));
            environmentVariables.Add("Newsarr_IssueFile_Count", message.IssueFiles.Count.ToString());
            environmentVariables.Add("Newsarr_IssueFile_RelativePaths", string.Join("|", issueFiles.Select(f => f.RelativePath)));
            environmentVariables.Add("Newsarr_IssueFile_Paths", string.Join("|", issueFiles.Select(f => Path.Combine(newspaper.Path, f.RelativePath))));
            environmentVariables.Add("Newsarr_IssueFile_IssueIds", string.Join(",", issues.Select(e => e.Id)));
            environmentVariables.Add("Newsarr_IssueFile_SeasonNumber", issues.First().SeasonNumber.ToString());
            environmentVariables.Add("Newsarr_IssueFile_IssueNumbers", string.Join(",", issues.Select(e => e.IssueNumber)));
            environmentVariables.Add("Newsarr_IssueFile_IssueAirDates", string.Join(",", issues.Select(e => e.AirDate)));
            environmentVariables.Add("Newsarr_IssueFile_IssueAirDatesUtc", string.Join(",", issues.Select(e => e.AirDateUtc)));
            environmentVariables.Add("Newsarr_IssueFile_IssueTitles", string.Join("|", issues.Select(e => e.Title)));
            environmentVariables.Add("Newsarr_IssueFile_IssueOverviews", string.Join("|", issues.Select(e => e.Overview)));
            environmentVariables.Add("Newsarr_IssueFile_FinaleTypes", string.Join("|", issues.Select(e => e.FinaleType)));
            environmentVariables.Add("Newsarr_IssueFile_Qualities", string.Join("|", issueFiles.Select(f => f.Quality.Quality.Name)));
            environmentVariables.Add("Newsarr_IssueFile_QualityVersions", string.Join("|", issueFiles.Select(f => f.Quality.Revision.Version)));
            environmentVariables.Add("Newsarr_IssueFile_ReleaseGroups", string.Join("|", issueFiles.Select(f => f.ReleaseGroup)));
            environmentVariables.Add("Newsarr_IssueFile_SceneNames", string.Join("|", issueFiles.Select(f => f.SceneName)));
            environmentVariables.Add("Newsarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Newsarr_Release_Group", message.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Newsarr_Release_Quality", message.ReleaseQuality.Quality.Name);
            environmentVariables.Add("Newsarr_Release_QualityVersion", message.ReleaseQuality.Revision.Version.ToString());
            environmentVariables.Add("Newsarr_Release_Indexer", message.Release?.Indexer ?? string.Empty);
            environmentVariables.Add("Newsarr_Release_Size", message.Release?.Size.ToString() ?? string.Empty);
            environmentVariables.Add("Newsarr_Release_Title", message.Release?.Title ?? string.Empty);

            // Prefer the release type from the release, otherwise use the first imported file (useful for untracked manual imports)
            environmentVariables.Add("Newsarr_Release_ReleaseType", message.Release == null ? message.IssueFiles.First().ReleaseType.ToString() : message.Release.ReleaseType.ToString());
            environmentVariables.Add("Newsarr_SourcePath", sourcePath);
            environmentVariables.Add("Newsarr_SourceFolder", Path.GetDirectoryName(sourcePath));
            environmentVariables.Add("Newsarr_DestinationPath", message.DestinationPath);
            environmentVariables.Add("Newsarr_DestinationFolder", Path.GetDirectoryName(message.DestinationPath));

            ExecuteScript(environmentVariables);
        }

        public override void OnRename(Newspaper newspaper, List<RenamedIssueFile> renamedFiles)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Rename");
            AddNewspaperVariables(environmentVariables, newspaper);

            environmentVariables.Add("Newsarr_IssueFile_Ids", string.Join(",", renamedFiles.Select(e => e.IssueFile.Id)));
            environmentVariables.Add("Newsarr_IssueFile_RelativePaths", string.Join("|", renamedFiles.Select(e => e.IssueFile.RelativePath)));
            environmentVariables.Add("Newsarr_IssueFile_Paths", string.Join("|", renamedFiles.Select(e => Path.Combine(newspaper.Path, e.IssueFile.RelativePath))));
            environmentVariables.Add("Newsarr_IssueFile_PreviousRelativePaths", string.Join("|", renamedFiles.Select(e => e.PreviousRelativePath)));
            environmentVariables.Add("Newsarr_IssueFile_PreviousPaths", string.Join("|", renamedFiles.Select(e => e.PreviousPath)));

            ExecuteScript(environmentVariables);
        }

        public override void OnIssueFileDelete(IssueDeleteMessage deleteMessage)
        {
            var newspaper = deleteMessage.Newspaper;
            var issueFile = deleteMessage.IssueFile;

            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "IssueFileDelete");
            AddNewspaperVariables(environmentVariables, newspaper);

            environmentVariables.Add("Newsarr_IssueFile_Id", issueFile.Id.ToString());
            environmentVariables.Add("Newsarr_IssueFile_IssueCount", issueFile.Issues.Value.Count.ToString());
            environmentVariables.Add("Newsarr_IssueFile_RelativePath", issueFile.RelativePath);
            environmentVariables.Add("Newsarr_IssueFile_Path", Path.Combine(newspaper.Path, issueFile.RelativePath));
            environmentVariables.Add("Newsarr_IssueFile_IssueIds", string.Join(",", issueFile.Issues.Value.Select(e => e.Id)));
            environmentVariables.Add("Newsarr_IssueFile_SeasonNumber", issueFile.SeasonNumber.ToString());
            environmentVariables.Add("Newsarr_IssueFile_IssueNumbers", string.Join(",", issueFile.Issues.Value.Select(e => e.IssueNumber)));
            environmentVariables.Add("Newsarr_IssueFile_IssueAirDates", string.Join(",", issueFile.Issues.Value.Select(e => e.AirDate)));
            environmentVariables.Add("Newsarr_IssueFile_IssueAirDatesUtc", string.Join(",", issueFile.Issues.Value.Select(e => e.AirDateUtc)));
            environmentVariables.Add("Newsarr_IssueFile_IssueTitles", string.Join("|", issueFile.Issues.Value.Select(e => e.Title)));
            environmentVariables.Add("Newsarr_IssueFile_IssueOverviews", string.Join("|", issueFile.Issues.Value.Select(e => e.Overview)));
            environmentVariables.Add("Newsarr_IssueFile_Quality", issueFile.Quality.Quality.Name);
            environmentVariables.Add("Newsarr_IssueFile_QualityVersion", issueFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Newsarr_IssueFile_ReleaseGroup", issueFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Newsarr_IssueFile_SceneName", issueFile.SceneName ?? string.Empty);
            environmentVariables.Add("Newsarr_IssueFile_DeleteReason", deleteMessage.Reason.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnNewspaperAdd(NewspaperAddMessage message)
        {
            var newspaper = message.Newspaper;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "NewspaperAdd");
            AddNewspaperVariables(environmentVariables, newspaper);

            ExecuteScript(environmentVariables);
        }

        public override void OnNewspaperDelete(NewspaperDeleteMessage deleteMessage)
        {
            var newspaper = deleteMessage.Newspaper;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "NewspaperDelete");
            AddNewspaperVariables(environmentVariables, newspaper);

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "HealthIssue");

            environmentVariables.Add("Newsarr_Health_Issue_Level", Enum.GetName(typeof(HealthCheckResult), healthCheck.Type));
            environmentVariables.Add("Newsarr_Health_Issue_Message", healthCheck.Message);
            environmentVariables.Add("Newsarr_Health_Issue_Type", healthCheck.Source.Name);
            environmentVariables.Add("Newsarr_Health_Issue_Wiki", healthCheck.WikiUrl.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthRestored(HealthCheck.HealthCheck previousCheck)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "HealthRestored");

            environmentVariables.Add("Newsarr_Health_Restored_Level", Enum.GetName(typeof(HealthCheckResult), previousCheck.Type));
            environmentVariables.Add("Newsarr_Health_Restored_Message", previousCheck.Message);
            environmentVariables.Add("Newsarr_Health_Restored_Type", previousCheck.Source.Name);
            environmentVariables.Add("Newsarr_Health_Restored_Wiki", previousCheck.WikiUrl.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ApplicationUpdate");

            environmentVariables.Add("Newsarr_Update_Message", updateMessage.Message);
            environmentVariables.Add("Newsarr_Update_NewVersion", updateMessage.NewVersion.ToString());
            environmentVariables.Add("Newsarr_Update_PreviousVersion", updateMessage.PreviousVersion.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnManualInteractionRequired(ManualInteractionRequiredMessage message)
        {
            var newspaper = message.Newspaper;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ManualInteractionRequired");

            AddNewspaperVariables(environmentVariables, newspaper);

            environmentVariables.Add("Newsarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Size", message.TrackedDownload.DownloadItem?.TotalSize.ToString() ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Title", message.TrackedDownload.DownloadItem?.Title ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            if (!_diskProvider.FileExists(Settings.Path))
            {
                failures.Add(new NzbDroneValidationFailure("Path", _localizationService.GetLocalizedString("NotificationsCustomScriptValidationFileDoesNotExist")));
            }

            if (failures.Empty())
            {
                try
                {
                    var environmentVariables = new StringDictionary();
                    environmentVariables.Add("Newsarr_EventType", "Test");
                    environmentVariables.Add("Newsarr_InstanceName", _configFileProvider.InstanceName);
                    environmentVariables.Add("Newsarr_ApplicationUrl", _configService.ApplicationUrl);

                    var processOutput = ExecuteScript(environmentVariables);

                    if (processOutput.ExitCode != 0)
                    {
                        failures.Add(new NzbDroneValidationFailure(string.Empty, $"Script exited with code: {processOutput.ExitCode}"));
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex);
                    failures.Add(new NzbDroneValidationFailure(string.Empty, ex.Message));
                }
            }

            return new ValidationResult(failures);
        }

        private ProcessOutput ExecuteScript(StringDictionary environmentVariables)
        {
            _logger.Debug("Executing external script: {0}", Settings.Path);

            var processOutput = _processProvider.StartAndCapture(Settings.Path, Settings.Arguments, environmentVariables);

            _logger.Debug("Executed external script: {0} - Status: {1}", Settings.Path, processOutput.ExitCode);
            _logger.Debug("Script Output: \r\n{0}", string.Join("\r\n", processOutput.Lines));

            return processOutput;
        }

        private bool ValidatePathParent(string possibleParent, string path)
        {
            return possibleParent.IsParentPath(path);
        }

        private List<string> GetTagLabels(Newspaper newspaper)
        {
            if (newspaper == null)
            {
                return new List<string>();
            }

            return _tagRepository.GetTags(newspaper.Tags)
                .Select(s => s.Label)
                .Where(l => l.IsNotNullOrWhiteSpace())
                .OrderBy(l => l)
                .ToList();
        }

        private void AddInstanceVariables(StringDictionary environmentVariables, string eventType)
        {
            environmentVariables.Add("Newsarr_EventType", eventType);
            environmentVariables.Add("Newsarr_InstanceName", _configFileProvider.InstanceName);
            environmentVariables.Add("Newsarr_ApplicationUrl", _configService.ApplicationUrl);
        }

        private void AddNewspaperVariables(StringDictionary environmentVariables, Newspaper newspaper)
        {
            if (newspaper == null)
            {
                return;
            }

            environmentVariables.Add("Newsarr_Newspaper_Id", newspaper.Id.ToString());
            environmentVariables.Add("Newsarr_Newspaper_Title", newspaper.Title);
            environmentVariables.Add("Newsarr_Newspaper_TitleSlug", newspaper.TitleSlug);
            environmentVariables.Add("Newsarr_Newspaper_Path", newspaper.Path);
            environmentVariables.Add("Newsarr_Newspaper_TvdbId", newspaper.TvdbId.ToString());
            environmentVariables.Add("Newsarr_Newspaper_TvMazeId", newspaper.TvMazeId.ToString());
            environmentVariables.Add("Newsarr_Newspaper_TmdbId", newspaper.TmdbId.ToString());
            environmentVariables.Add("Newsarr_Newspaper_ImdbId", newspaper.ImdbId ?? string.Empty);
            environmentVariables.Add("Newsarr_Newspaper_Type", newspaper.NewspaperType.ToString());
            environmentVariables.Add("Newsarr_Newspaper_Year", newspaper.Year.ToString());
            environmentVariables.Add("Newsarr_Newspaper_OriginalCountry", newspaper.OriginalCountry);
            environmentVariables.Add("Newsarr_Newspaper_OriginalLanguage", IsoLanguages.Get(newspaper.OriginalLanguage).ThreeLetterCode);
            environmentVariables.Add("Newsarr_Newspaper_Genres", string.Join("|", newspaper.Genres));
            environmentVariables.Add("Newsarr_Newspaper_Tags", string.Join("|", GetTagLabels(newspaper)));
        }
    }
}
