using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tags;

namespace NzbDrone.Core.MediaFiles
{
    public interface IImportScript
    {
        public ScriptImportDecision TryImport(string sourcePath, string destinationFilePath, LocalIssue localIssue, IssueFile issueFile, TransferMode mode);
    }

    public class ImportScriptService : IImportScript
    {
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IVideoFileInfoReader _videoFileInfoReader;
        private readonly IProcessProvider _processProvider;
        private readonly IConfigService _configService;
        private readonly ITagRepository _tagRepository;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public ImportScriptService(IProcessProvider processProvider,
                                   IVideoFileInfoReader videoFileInfoReader,
                                   IConfigService configService,
                                   IConfigFileProvider configFileProvider,
                                   ITagRepository tagRepository,
                                   IDiskProvider diskProvider,
                                   Logger logger)
        {
            _processProvider = processProvider;
            _videoFileInfoReader = videoFileInfoReader;
            _configService = configService;
            _configFileProvider = configFileProvider;
            _tagRepository = tagRepository;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        private static readonly Regex OutputRegex = new Regex(@"^(?:\[(?:(?<mediaFile>MediaFile)|(?<extraFile>ExtraFile))\]\s?(?<fileName>.+)|(?<preventExtraImport>\[PreventExtraImport\])|\[MoveStatus\]\s?(?:(?<deferMove>DeferMove)|(?<moveComplete>MoveComplete)|(?<renameRequested>RenameRequested)))$", RegexOptions.Compiled);

        private ScriptImportInfo ProcessOutput(List<ProcessOutputLine> processOutputLines)
        {
            var possibleExtraFiles = new List<string>();
            string mediaFile = null;
            var decision = ScriptImportDecision.MoveComplete;
            var importExtraFiles = true;

            foreach (var line in processOutputLines)
            {
                var match = OutputRegex.Match(line.Content);

                if (match.Groups["mediaFile"].Success)
                {
                    if (mediaFile is not null)
                    {
                        throw new ScriptImportException("Script output contains multiple media files. Only one media file can be returned.");
                    }

                    mediaFile = match.Groups["fileName"].Value;

                    if (!MediaFileExtensions.Extensions.Contains(Path.GetExtension(mediaFile)))
                    {
                        throw new ScriptImportException("Script output contains invalid media file: {0}", mediaFile);
                    }
                    else if (!_diskProvider.FileExists(mediaFile))
                    {
                        throw new ScriptImportException("Script output contains non-existent media file: {0}", mediaFile);
                    }
                }
                else if (match.Groups["extraFile"].Success)
                {
                    var fileName = match.Groups["fileName"].Value;

                    if (!_diskProvider.FileExists(fileName))
                    {
                        _logger.Warn("Script output contains non-existent possible extra file: {0}", fileName);
                    }

                    possibleExtraFiles.Add(fileName);
                }
                else if (match.Groups["moveComplete"].Success)
                {
                    decision = ScriptImportDecision.MoveComplete;
                }
                else if (match.Groups["renameRequested"].Success)
                {
                    decision = ScriptImportDecision.RenameRequested;
                }
                else if (match.Groups["deferMove"].Success)
                {
                    decision = ScriptImportDecision.DeferMove;
                }
                else if (match.Groups["preventExtraImport"].Success)
                {
                    importExtraFiles = false;
                }
            }

            return new ScriptImportInfo(possibleExtraFiles, mediaFile, decision, importExtraFiles);
        }

        public ScriptImportDecision TryImport(string sourcePath, string destinationFilePath, LocalIssue localIssue, IssueFile issueFile, TransferMode mode)
        {
            var newspaper = localIssue.Newspaper;
            var oldFiles = localIssue.OldFiles;
            var downloadClientInfo = localIssue.DownloadItem?.DownloadClientInfo;
            var downloadId = localIssue.DownloadItem?.DownloadId;

            if (!_configService.UseScriptImport)
            {
                return ScriptImportDecision.DeferMove;
            }

            var environmentVariables = new StringDictionary();

            environmentVariables.Add("Newsarr_SourcePath", sourcePath);
            environmentVariables.Add("Newsarr_DestinationPath", destinationFilePath);

            environmentVariables.Add("Newsarr_InstanceName", _configFileProvider.InstanceName);
            environmentVariables.Add("Newsarr_ApplicationUrl", _configService.ApplicationUrl);
            environmentVariables.Add("Newsarr_TransferMode", mode.ToString());

            environmentVariables.Add("Newsarr_Newspaper_Id", newspaper.Id.ToString());
            environmentVariables.Add("Newsarr_Newspaper_Title", newspaper.Title);
            environmentVariables.Add("Newsarr_Newspaper_TitleSlug", newspaper.TitleSlug);
            environmentVariables.Add("Newsarr_Newspaper_Path", newspaper.Path);
            environmentVariables.Add("Newsarr_Newspaper_TvdbId", newspaper.TvdbId.ToString());
            environmentVariables.Add("Newsarr_Newspaper_TvMazeId", newspaper.TvMazeId.ToString());
            environmentVariables.Add("Newsarr_Newspaper_TmdbId", newspaper.TmdbId.ToString());
            environmentVariables.Add("Newsarr_Newspaper_ImdbId", newspaper.ImdbId ?? string.Empty);
            environmentVariables.Add("Newsarr_Newspaper_Type", newspaper.NewspaperType.ToString());
            environmentVariables.Add("Newsarr_Newspaper_OriginalLanguage", IsoLanguages.Get(newspaper.OriginalLanguage).ThreeLetterCode);
            environmentVariables.Add("Newsarr_Newspaper_Genres", string.Join("|", newspaper.Genres));
            environmentVariables.Add("Newsarr_Newspaper_Tags", string.Join("|", _tagRepository.GetTags(newspaper.Tags).Select(t => t.Label)));

            environmentVariables.Add("Newsarr_IssueFile_IssueCount", localIssue.Issues.Count.ToString());
            environmentVariables.Add("Newsarr_IssueFile_IssueIds", string.Join(",", localIssue.Issues.Select(e => e.Id)));
            environmentVariables.Add("Newsarr_IssueFile_SeasonNumber", localIssue.SeasonNumber.ToString());
            environmentVariables.Add("Newsarr_IssueFile_IssueNumbers", string.Join(",", localIssue.Issues.Select(e => e.IssueNumber)));
            environmentVariables.Add("Newsarr_IssueFile_IssueAirDates", string.Join(",", localIssue.Issues.Select(e => e.AirDate)));
            environmentVariables.Add("Newsarr_IssueFile_IssueAirDatesUtc", string.Join(",", localIssue.Issues.Select(e => e.AirDateUtc)));
            environmentVariables.Add("Newsarr_IssueFile_IssueTitles", string.Join("|", localIssue.Issues.Select(e => e.Title)));
            environmentVariables.Add("Newsarr_IssueFile_IssueOverviews", string.Join("|", localIssue.Issues.Select(e => e.Overview)));
            environmentVariables.Add("Newsarr_IssueFile_Quality", localIssue.Quality.Quality.Name);
            environmentVariables.Add("Newsarr_IssueFile_QualityVersion", localIssue.Quality.Revision.Version.ToString());
            environmentVariables.Add("Newsarr_IssueFile_ReleaseGroup", localIssue.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Newsarr_IssueFile_SceneName", localIssue.SceneName ?? string.Empty);

            environmentVariables.Add("Newsarr_Download_Client", downloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Client_Type", downloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Newsarr_Download_Id", downloadId ?? string.Empty);

            if (localIssue.MediaInfo == null)
            {
                _logger.Trace("MediaInfo is null for issue file import. This may cause issues with the import script.");
            }
            else
            {
                environmentVariables.Add("Newsarr_IssueFile_MediaInfo_AudioChannels",
                    MediaInfoFormatter.FormatAudioChannels(localIssue.MediaInfo.PrimaryAudioStream).ToString());
                environmentVariables.Add("Newsarr_IssueFile_MediaInfo_AudioCodec",
                    MediaInfoFormatter.FormatAudioCodec(localIssue.MediaInfo.PrimaryAudioStream, null));
                environmentVariables.Add("Newsarr_IssueFile_MediaInfo_AudioLanguages",
                    localIssue.MediaInfo.AudioStreams?.Select(l => l.Language).Distinct().ConcatToString(" / "));
                environmentVariables.Add("Newsarr_IssueFile_MediaInfo_Languages",
                    localIssue.MediaInfo.AudioStreams?.Select(l => l.Language).ConcatToString(" / "));
                environmentVariables.Add("Newsarr_IssueFile_MediaInfo_Height",
                    localIssue.MediaInfo.Height.ToString());
                environmentVariables.Add("Newsarr_IssueFile_MediaInfo_Width", localIssue.MediaInfo.Width.ToString());
                environmentVariables.Add("Newsarr_IssueFile_MediaInfo_Subtitles",
                    localIssue.MediaInfo.SubtitleStreams?.Select(l => l.Language).ConcatToString(" / "));
                environmentVariables.Add("Newsarr_IssueFile_MediaInfo_VideoCodec",
                    MediaInfoFormatter.FormatVideoCodec(localIssue.MediaInfo, null));
                environmentVariables.Add("Newsarr_IssueFile_MediaInfo_VideoDynamicRangeType",
                    MediaInfoFormatter.FormatVideoDynamicRangeType(localIssue.MediaInfo));
            }

            environmentVariables.Add("Newsarr_IssueFile_CustomFormat", string.Join("|", localIssue.CustomFormats));
            environmentVariables.Add("Newsarr_IssueFile_CustomFormatScore", localIssue.CustomFormatScore.ToString());

            if (oldFiles.Any())
            {
                environmentVariables.Add("Newsarr_DeletedRelativePaths", string.Join("|", oldFiles.Select(e => e.IssueFile.RelativePath)));
                environmentVariables.Add("Newsarr_DeletedPaths", string.Join("|", oldFiles.Select(e => Path.Combine(newspaper.Path, e.IssueFile.RelativePath))));
                environmentVariables.Add("Newsarr_DeletedDateAdded", string.Join("|", oldFiles.Select(e => e.IssueFile.DateAdded)));
                environmentVariables.Add("Newsarr_DeletedRecycleBinPaths", string.Join("|", oldFiles.Select(e => e.RecycleBinPath ?? string.Empty)));
            }

            _logger.Debug("Executing external script: {0}", _configService.ScriptImportPath);

            var processOutput = _processProvider.StartAndCapture(_configService.ScriptImportPath, $"\"{sourcePath}\" \"{destinationFilePath}\"", environmentVariables);

            _logger.Debug("Script Output: \r\n{0}", string.Join("\r\n", processOutput.Lines));

            if (processOutput.ExitCode != 0)
            {
                throw new ScriptImportException("Script exited with non-zero exit code: {0}", processOutput.ExitCode);
            }

            var scriptImportInfo = ProcessOutput(processOutput.Lines);

            var mediaFile = scriptImportInfo.MediaFile ?? destinationFilePath;
            localIssue.PossibleExtraFiles = scriptImportInfo.PossibleExtraFiles;

            issueFile.RelativePath = newspaper.Path.GetRelativePath(mediaFile);
            issueFile.Path = mediaFile;

            var exitCode = processOutput.ExitCode;

            localIssue.ShouldImportExtras = scriptImportInfo.ImportExtraFiles;

            if (scriptImportInfo.Decision != ScriptImportDecision.DeferMove)
            {
                localIssue.ScriptImported = true;
            }

            if (scriptImportInfo.Decision == ScriptImportDecision.RenameRequested)
            {
                issueFile.MediaInfo = _videoFileInfoReader.GetMediaInfo(mediaFile);
                issueFile.Path = null;
            }

            return scriptImportInfo.Decision;
        }
    }
}
