using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.IssueImport.Aggregation;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.IssueImport.Manual
{
    public interface IManualImportService
    {
        List<ManualImportItem> GetMediaFiles(int newspaperId, int? seasonNumber);
        List<ManualImportItem> GetMediaFiles(string path, string downloadId, int? newspaperId, bool filterExistingFiles);
        ManualImportItem ReprocessItem(string path, string downloadId, int newspaperId, int? seasonNumber, List<int> issueIds, string releaseGroup, QualityModel quality, List<Language> languages, int indexerFlags, ReleaseType releaseType);
    }

    public class ManualImportService : IExecute<ManualImportCommand>, IManualImportService
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IParsingService _parsingService;
        private readonly IDiskScanService _diskScanService;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly INewspaperService _newspaperService;
        private readonly IIssueService _issueService;
        private readonly IImportApprovedIssues _importApprovedIssues;
        private readonly IAggregationService _aggregationService;
        private readonly ITrackedDownloadService _trackedDownloadService;
        private readonly IDownloadedIssuesImportService _downloadedIssuesImportService;
        private readonly IMediaFileService _mediaFileService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly ILocalIssueCustomFormatCalculationService _localIssueFormatCalculator;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public ManualImportService(IDiskProvider diskProvider,
                                   IParsingService parsingService,
                                   IDiskScanService diskScanService,
                                   IMakeImportDecision importDecisionMaker,
                                   INewspaperService newspaperService,
                                   IIssueService issueService,
                                   IAggregationService aggregationService,
                                   IImportApprovedIssues importApprovedIssues,
                                   ITrackedDownloadService trackedDownloadService,
                                   IDownloadedIssuesImportService downloadedIssuesImportService,
                                   IMediaFileService mediaFileService,
                                   ILocalIssueCustomFormatCalculationService localIssueFormatCalculator,
                                   ICustomFormatCalculationService formatCalculator,
                                   IEventAggregator eventAggregator,
                                   Logger logger)
        {
            _diskProvider = diskProvider;
            _parsingService = parsingService;
            _diskScanService = diskScanService;
            _importDecisionMaker = importDecisionMaker;
            _newspaperService = newspaperService;
            _issueService = issueService;
            _aggregationService = aggregationService;
            _importApprovedIssues = importApprovedIssues;
            _trackedDownloadService = trackedDownloadService;
            _downloadedIssuesImportService = downloadedIssuesImportService;
            _mediaFileService = mediaFileService;
            _localIssueFormatCalculator = localIssueFormatCalculator;
            _formatCalculator = formatCalculator;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public List<ManualImportItem> GetMediaFiles(int newspaperId, int? seasonNumber)
        {
            var newspaper = _newspaperService.GetNewspaper(newspaperId);
            var directoryInfo = new DirectoryInfo(newspaper.Path);
            var newspaperFiles = seasonNumber.HasValue ? _mediaFileService.GetFilesBySeason(newspaperId, seasonNumber.Value) : _mediaFileService.GetFilesByNewspaper(newspaperId);
            var issues = _issueService.GetIssueByNewspaper(newspaper.Id);

            var items = newspaperFiles.Select(issueFile => MapItem(issueFile, newspaper, directoryInfo.Name, issues)).ToList();

            if (!seasonNumber.HasValue && directoryInfo.Exists)
            {
                var mediaFiles = _diskScanService.FilterPaths(newspaper.Path, _diskScanService.GetVideoFiles(newspaper.Path)).ToList();
                var unmappedFiles = MediaFileService.FilterExistingFiles(mediaFiles, newspaperFiles, newspaper);

                items.AddRange(unmappedFiles.Select(file =>
                    new ManualImportItem
                    {
                        Path = Path.Combine(newspaper.Path, file),
                        FolderName = directoryInfo.Name,
                        RelativePath = newspaper.Path.GetRelativePath(file),
                        Name = Path.GetFileNameWithoutExtension(file),
                        Newspaper = newspaper,
                        SeasonNumber = null,
                        Issues = new List<Issue>(),
                        ReleaseGroup = null,
                        Quality = new QualityModel(Quality.Unknown),
                        Languages = new List<Language> { Language.Unknown },
                        Size = _diskProvider.GetFileSize(file),
                        Rejections = Enumerable.Empty<ImportRejection>()
                    }));
            }

            return items;
        }

        public List<ManualImportItem> GetMediaFiles(string path, string downloadId, int? newspaperId, bool filterExistingFiles)
        {
            if (downloadId.IsNotNullOrWhiteSpace())
            {
                var trackedDownload = _trackedDownloadService.Find(downloadId);

                if (trackedDownload?.ImportItem == null)
                {
                    return new List<ManualImportItem>();
                }

                path = trackedDownload.ImportItem.OutputPath.FullPath;
            }

            if (!_diskProvider.FolderExists(path))
            {
                if (!_diskProvider.FileExists(path))
                {
                    return new List<ManualImportItem>();
                }

                var rootFolder = Path.GetDirectoryName(path);
                return new List<ManualImportItem> { ProcessFile(rootFolder, rootFolder, path, downloadId) };
            }

            return ProcessFolder(path, path, downloadId, newspaperId, filterExistingFiles);
        }

        public ManualImportItem ReprocessItem(string path, string downloadId, int newspaperId, int? seasonNumber, List<int> issueIds, string releaseGroup, QualityModel quality, List<Language> languages, int indexerFlags, ReleaseType releaseType)
        {
            var rootFolder = Path.GetDirectoryName(path);
            var newspaper = _newspaperService.GetNewspaper(newspaperId);

            var languageParse = LanguageParser.ParseLanguages(path);

            if (languageParse.Count <= 1 && languageParse.First() == Language.Unknown && newspaper != null)
            {
                languageParse = new List<Language> { newspaper.OriginalLanguage };
                _logger.Debug("Language couldn't be parsed from release, falling back to newspaper original language: {0}", newspaper.OriginalLanguage.Name);
            }

            if (issueIds.Any())
            {
                var downloadClientItem = GetTrackedDownload(downloadId)?.DownloadItem;
                var issues = _issueService.GetIssues(issueIds);
                var finalReleaseGroup = releaseGroup ?? Parser.ReleaseGroupParser.ParseReleaseGroup(path);
                var finalQuality = quality.Quality == Quality.Unknown ? QualityParser.ParseQuality(path) : quality;
                var finalLanguages =
                    languages?.Count <= 1 && (languages?.SingleOrDefault() ?? Language.Unknown) == Language.Unknown
                        ? languageParse
                        : languages;

                var localIssue = new LocalIssue();
                localIssue.Newspaper = newspaper;
                localIssue.Issues = issues;
                localIssue.FileIssueInfo = Parser.Parser.ParsePath(path);
                localIssue.DownloadClientIssueInfo = downloadClientItem == null ? null : Parser.Parser.ParseTitle(downloadClientItem.Title);
                localIssue.DownloadItem = downloadClientItem;
                localIssue.Path = path;
                localIssue.SceneSource = SceneSource(newspaper, rootFolder);
                localIssue.ExistingFile = newspaper.Path.IsParentPath(path);
                localIssue.Size = _diskProvider.GetFileSize(path);
                localIssue.ReleaseGroup = finalReleaseGroup;
                localIssue.Languages = finalLanguages;
                localIssue.Quality = finalQuality;
                localIssue.IndexerFlags = (IndexerFlags)indexerFlags;
                localIssue.ReleaseType = releaseType;

                _localIssueFormatCalculator.UpdateIssueCustomFormats(localIssue);

                // Augment issue file so imported files have all additional information an automatic import would
                localIssue = _aggregationService.Augment(localIssue, downloadClientItem);

                // Reapply the user-chosen values.
                localIssue.Newspaper = newspaper;
                localIssue.Issues = issues;
                localIssue.ReleaseGroup = finalReleaseGroup;
                localIssue.Quality = finalQuality;
                localIssue.Languages = finalLanguages;
                localIssue.IndexerFlags = (IndexerFlags)indexerFlags;
                localIssue.ReleaseType = releaseType;

                var decision = _importDecisionMaker.GetDecision(localIssue, downloadClientItem);

                // The user picked the issues, so the season no longer has to come from the file name
                var rejections = decision.Rejections.Where(r => r.Reason != ImportRejectionReason.MultiSeason).ToArray();

                return MapItem(new ImportDecision(localIssue, rejections), rootFolder, downloadId, null);
            }

            // This case will happen if the user selected a season, but didn't select the issues in the season then changed the language or quality.
            // Instead of overriding their season selection let it persist and reject it with an appropriate error.

            if (seasonNumber.HasValue)
            {
                var downloadClientItem = GetTrackedDownload(downloadId)?.DownloadItem;

                var localIssue = new LocalIssue
                {
                    Newspaper = newspaper,
                    Issues = new List<Issue>(),
                    FileIssueInfo = Parser.Parser.ParsePath(path),
                    DownloadClientIssueInfo = downloadClientItem == null
                        ? null
                        : Parser.Parser.ParseTitle(downloadClientItem.Title),
                    DownloadItem = downloadClientItem,
                    Path = path,
                    SceneSource = SceneSource(newspaper, rootFolder),
                    ExistingFile = newspaper.Path.IsParentPath(path),
                    Size = _diskProvider.GetFileSize(path),
                    ReleaseGroup = releaseGroup ?? Parser.ReleaseGroupParser.ParseReleaseGroup(path),
                    Languages = languages?.Count <= 1 && (languages?.SingleOrDefault() ?? Language.Unknown) == Language.Unknown ? LanguageParser.ParseLanguages(path) : languages,
                    Quality = quality.Quality == Quality.Unknown ? QualityParser.ParseQuality(path) : quality,
                    IndexerFlags = (IndexerFlags)indexerFlags,
                    ReleaseType = releaseType
                };

                return MapItem(new ImportDecision(localIssue, new ImportRejection(ImportRejectionReason.NoIssues, "Issues not selected")), rootFolder, downloadId, null);
            }

            return ProcessFile(rootFolder, rootFolder, path, downloadId, newspaper);
        }

        private List<ManualImportItem> ProcessFolder(string rootFolder, string baseFolder, string downloadId, int? newspaperId, bool filterExistingFiles)
        {
            DownloadClientItem downloadClientItem = null;
            Newspaper newspaper = null;

            var directoryInfo = new DirectoryInfo(baseFolder);

            if (newspaperId.HasValue)
            {
                newspaper = _newspaperService.GetNewspaper(newspaperId.Value);
            }
            else
            {
                newspaper = _parsingService.GetNewspaper(directoryInfo.Name);
            }

            if (downloadId.IsNotNullOrWhiteSpace())
            {
                var trackedDownload = _trackedDownloadService.Find(downloadId);
                downloadClientItem = trackedDownload.DownloadItem;

                if (newspaper == null)
                {
                    newspaper = trackedDownload.RemoteIssue?.Newspaper;
                }
            }

            if (newspaper == null)
            {
                // Filter paths based on the rootFolder, so files in subfolders that should be ignored are ignored.
                // It will lead to some extra directories being checked for files, but it saves the processing of them and is cleaner than
                // teaching FilterPaths to know whether it's processing a file or a folder and changing it's filtering based on that.

                // If the newspaper is unknown for the directory and there are more than 100 files in the folder don't process the items before returning.
                var files = _diskScanService.FilterPaths(rootFolder, _diskScanService.GetVideoFiles(baseFolder, false));

                if (files.Count > 100)
                {
                    _logger.Warn("Unable to determine newspaper from folder name and found more than 100 files. Skipping parsing");
                    return ProcessDownloadDirectory(rootFolder, files);
                }

                var subfolders = _diskScanService.FilterPaths(rootFolder, _diskProvider.GetDirectories(baseFolder));

                var processedFiles = files.Select(file => ProcessFile(rootFolder, baseFolder, file, downloadId));
                var processedFolders = subfolders.SelectMany(subfolder => ProcessFolder(rootFolder, subfolder, downloadId, null, filterExistingFiles));

                return processedFiles.Concat(processedFolders).Where(i => i != null).ToList();
            }

            var downloadClientItemInfo = downloadClientItem == null ? null : Parser.Parser.ParseTitle(downloadClientItem.Title);
            var folderInfo = Parser.Parser.ParseTitle(directoryInfo.Name);
            var newspaperFiles = _diskScanService.FilterPaths(rootFolder, _diskScanService.GetVideoFiles(baseFolder).ToList());
            var decisions = _importDecisionMaker.GetImportDecisions(newspaperFiles, newspaper, downloadClientItem, downloadClientItemInfo, folderInfo, SceneSource(newspaper, baseFolder), filterExistingFiles);

            return decisions.Select(decision => MapItem(decision, rootFolder, downloadId, directoryInfo.Name)).ToList();
        }

        private ManualImportItem ProcessFile(string rootFolder, string baseFolder, string file, string downloadId, Newspaper newspaper = null)
        {
            try
            {
                var trackedDownload = GetTrackedDownload(downloadId);
                var relativeFile = baseFolder.GetRelativePath(file);

                var candidateMatches = new List<List<Newspaper>>();

                if (newspaper == null)
                {
                    var folderMatch = _parsingService.GetNewspaperMatch(relativeFile.Split('\\', '/')[0]);
                    newspaper = folderMatch.Newspaper;
                    candidateMatches.Add(folderMatch.AmbiguousNewspaper);
                }

                if (newspaper == null)
                {
                    var fileMatch = _parsingService.GetNewspaperMatch(relativeFile);
                    newspaper = fileMatch.Newspaper;
                    candidateMatches.Add(fileMatch.AmbiguousNewspaper);
                }

                if (trackedDownload != null && newspaper == null)
                {
                    newspaper = trackedDownload?.RemoteIssue?.Newspaper;
                }

                if (newspaper == null)
                {
                    var relativeParseInfo = Parser.Parser.ParsePath(relativeFile);

                    if (relativeParseInfo != null)
                    {
                        var titleMatches = _newspaperService.FindAllByTitle(relativeParseInfo.NewspaperTitle);

                        if (titleMatches.Count == 1)
                        {
                            newspaper = titleMatches.First();
                        }

                        candidateMatches.Add(titleMatches);
                    }
                }

                candidateMatches.Add(trackedDownload?.RemoteIssue?.AmbiguousNewspaper);

                if (newspaper == null)
                {
                    var localIssue = new LocalIssue();
                    localIssue.Path = file;
                    localIssue.ReleaseGroup = Parser.ReleaseGroupParser.ParseReleaseGroup(file);
                    localIssue.Quality = QualityParser.ParseQuality(file);
                    localIssue.Languages = LanguageParser.ParseLanguages(file);
                    localIssue.Size = _diskProvider.GetFileSize(file);

                    var ambiguousNewspaper = candidateMatches.FirstOrDefault(c => c.IsAmbiguous());

                    var rejection = ambiguousNewspaper != null
                        ? new ImportRejection(ImportRejectionReason.MultipleNewspaper, ambiguousNewspaper.ToAmbiguousNewspaperMessage())
                        : new ImportRejection(ImportRejectionReason.UnknownNewspaper, "Unknown Newspaper");

                    return MapItem(new ImportDecision(localIssue, rejection),
                        rootFolder,
                        downloadId,
                        null);
                }

                var downloadClientItemInfo = trackedDownload?.DownloadItem == null ? null : Parser.Parser.ParseTitle(trackedDownload.DownloadItem.Title);

                var importDecisions = _importDecisionMaker.GetImportDecisions(new List<string> { file },
                    newspaper,
                    trackedDownload?.DownloadItem,
                    downloadClientItemInfo,
                    null,
                    SceneSource(newspaper, baseFolder));

                if (importDecisions.Any())
                {
                    return MapItem(importDecisions.First(), rootFolder, downloadId, null);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to process file: {0}", file);
            }

            return new ManualImportItem
            {
                DownloadId = downloadId,
                Path = file,
                RelativePath = rootFolder.GetRelativePath(file),
                Name = Path.GetFileNameWithoutExtension(file),
                Size = _diskProvider.GetFileSize(file),
                Rejections = new List<ImportRejection>()
            };
        }

        private List<ManualImportItem> ProcessDownloadDirectory(string rootFolder, List<string> videoFiles)
        {
            var items = new List<ManualImportItem>();

            foreach (var file in videoFiles)
            {
                var localIssue = new LocalIssue();
                localIssue.Path = file;
                localIssue.Quality = new QualityModel(Quality.Unknown);
                localIssue.Languages = new List<Language> { Language.Unknown };
                localIssue.Size = _diskProvider.GetFileSize(file);

                items.Add(MapItem(new ImportDecision(localIssue), rootFolder, null, null));
            }

            return items;
        }

        private bool SceneSource(Newspaper newspaper, string folder)
        {
            return !(newspaper.Path.PathEquals(folder) || newspaper.Path.IsParentPath(folder));
        }

        private TrackedDownload GetTrackedDownload(string downloadId)
        {
            if (downloadId.IsNotNullOrWhiteSpace())
            {
                var trackedDownload = _trackedDownloadService.Find(downloadId);

                return trackedDownload;
            }

            return null;
        }

        private ManualImportItem MapItem(ImportDecision decision, string rootFolder, string downloadId, string folderName)
        {
            var item = new ManualImportItem();

            item.Path = decision.LocalIssue.Path;
            item.FolderName = folderName;
            item.RelativePath = rootFolder.GetRelativePath(decision.LocalIssue.Path);
            item.Name = Path.GetFileNameWithoutExtension(decision.LocalIssue.Path);
            item.DownloadId = downloadId;

            if (decision.LocalIssue.Issues.Any() && decision.LocalIssue.Issues.Select(c => c.SeasonNumber).Distinct().Count() == 1)
            {
                var seasons = decision.LocalIssue.Issues.Select(c => c.SeasonNumber).Distinct().ToList();

                if (seasons.Empty())
                {
                    _logger.Warn("Expected one season, but found none for: {0}", decision.LocalIssue.Path);
                }
                else if (seasons.Count > 1)
                {
                    _logger.Warn("Expected one season, but found {0} ({1}) for: {2}", seasons.Count, string.Join(", ", seasons), decision.LocalIssue.Path);
                }
                else
                {
                    item.SeasonNumber = decision.LocalIssue.SeasonNumber;
                    item.Issues = decision.LocalIssue.Issues;
                }
            }

            item.ReleaseGroup = decision.LocalIssue.ReleaseGroup;
            item.Quality = decision.LocalIssue.Quality;
            item.Languages = decision.LocalIssue.Languages;
            item.Size = _diskProvider.GetFileSize(decision.LocalIssue.Path);
            item.Rejections = decision.Rejections;
            item.IndexerFlags = (int)decision.LocalIssue.IndexerFlags;
            item.ReleaseType = decision.LocalIssue.ReleaseType;

            if (decision.LocalIssue.Newspaper != null)
            {
                item.Newspaper = decision.LocalIssue.Newspaper;

                if (item.SeasonNumber.HasValue)
                {
                    item.CustomFormats = _localIssueFormatCalculator.ParseIssueCustomFormats(decision.LocalIssue);
                    item.CustomFormatScore = item.Newspaper.QualityProfile?.Value.CalculateCustomFormatScore(item.CustomFormats) ?? 0;
                }
            }

            return item;
        }

        private ManualImportItem MapItem(IssueFile issueFile, Newspaper newspaper, string folderName, List<Issue> issues)
        {
            var item = new ManualImportItem();

            item.Path = Path.Combine(newspaper.Path, issueFile.RelativePath);
            item.FolderName = folderName;
            item.RelativePath = issueFile.RelativePath;
            item.Name = Path.GetFileNameWithoutExtension(issueFile.Path);
            item.Newspaper = newspaper;
            item.SeasonNumber = issueFile.SeasonNumber;
            item.Issues = issues.Where(e => e.IssueFileId == issueFile.Id).ToList();
            item.ReleaseGroup = issueFile.ReleaseGroup;
            item.Quality = issueFile.Quality;
            item.Languages = issueFile.Languages;
            item.IndexerFlags = (int)issueFile.IndexerFlags;
            item.ReleaseType = issueFile.ReleaseType;
            item.Size = _diskProvider.GetFileSize(item.Path);
            item.Rejections = Enumerable.Empty<ImportRejection>();
            item.IssueFileId = issueFile.Id;
            item.CustomFormats = _formatCalculator.ParseCustomFormat(issueFile, newspaper);

            return item;
        }

        public void Execute(ManualImportCommand message)
        {
            _logger.ProgressTrace("Manually importing {0} files using mode {1}", message.Files.Count, message.ImportMode);

            var imported = new List<ImportResult>();
            var importedTrackedDownload = new List<ManuallyImportedFile>();
            var importedUntrackedDownload = new List<ImportResult>();

            for (var i = 0; i < message.Files.Count; i++)
            {
                _logger.ProgressTrace("Processing file {0} of {1}", i + 1, message.Files.Count);

                var file = message.Files[i];
                var newspaper = _newspaperService.GetNewspaper(file.NewspaperId);
                var issues = _issueService.GetIssues(file.IssueIds);
                var fileIssueInfo = Parser.Parser.ParsePath(file.Path) ?? new ParsedIssueInfo();
                var existingFile = newspaper.Path.IsParentPath(file.Path);

                TrackedDownload trackedDownload = null;

                var localIssue = new LocalIssue
                {
                    ExistingFile = existingFile,
                    Issues = issues,
                    FileIssueInfo = fileIssueInfo,
                    Path = file.Path,
                    ReleaseGroup = file.ReleaseGroup,
                    Quality = file.Quality,
                    Languages = file.Languages,
                    IndexerFlags = (IndexerFlags)file.IndexerFlags,
                    ReleaseType = file.ReleaseType,
                    Newspaper = newspaper,
                    Size = 0
                };

                if (file.DownloadId.IsNotNullOrWhiteSpace())
                {
                    trackedDownload = _trackedDownloadService.Find(file.DownloadId);
                    localIssue.DownloadClientIssueInfo = trackedDownload?.RemoteIssue?.ParsedIssueInfo;
                    localIssue.DownloadItem = trackedDownload?.DownloadItem;
                }

                if (file.FolderName.IsNotNullOrWhiteSpace())
                {
                    localIssue.FolderIssueInfo = Parser.Parser.ParseTitle(file.FolderName);
                    localIssue.SceneSource = !existingFile;
                }

                // Augment issue file so imported files have all additional information an automatic import would
                localIssue = _aggregationService.Augment(localIssue, trackedDownload?.DownloadItem);

                // Apply the user-chosen values.
                localIssue.Newspaper = newspaper;
                localIssue.Issues = issues;
                localIssue.ReleaseGroup = file.ReleaseGroup;
                localIssue.Quality = file.Quality;
                localIssue.IndexerFlags = (IndexerFlags)file.IndexerFlags;
                localIssue.ReleaseType = file.ReleaseType;

                if (file.Languages is { Count: > 0 } && file.Languages.All(l => l is not null && l.IsValid()))
                {
                    localIssue.Languages = file.Languages;
                }

                _localIssueFormatCalculator.UpdateIssueCustomFormats(localIssue);

                // TODO: Cleanup non-tracked downloads

                var importDecision = new ImportDecision(localIssue);

                if (trackedDownload == null)
                {
                    var importResult = _importApprovedIssues.Import(new List<ImportDecision> { importDecision }, !existingFile, null, message.ImportMode);

                    imported.AddRange(importResult);
                    importedUntrackedDownload.AddRange(importResult);
                }
                else
                {
                    var importResult = _importApprovedIssues.Import(new List<ImportDecision> { importDecision }, true, trackedDownload.DownloadItem, message.ImportMode).First();

                    imported.Add(importResult);

                    importedTrackedDownload.Add(new ManuallyImportedFile
                    {
                        TrackedDownload = trackedDownload,
                        ImportResult = importResult
                    });
                }
            }

            if (imported.Any())
            {
                _logger.ProgressTrace("Manually imported {0} files", imported.Count);
            }

            var untrackedImports = importedUntrackedDownload.Where(i => i.Result == ImportResultType.Imported).ToList();

            if (untrackedImports.Any())
            {
                foreach (var groupedUntrackedImport in untrackedImports.GroupBy(i => new { i.IssueFile.NewspaperId, i.IssueFile.SeasonNumber }))
                {
                    var localIssues = groupedUntrackedImport.Select(u => u.ImportDecision.LocalIssue).ToList();
                    var issueFiles = groupedUntrackedImport.Select(u => u.IssueFile).ToList();
                    var localIssue = localIssues.First();
                    var newspaper = localIssue.Newspaper;
                    var sourcePath = localIssues.Select(l => l.Path).ToList().GetLongestCommonPath();
                    var issues = localIssues.SelectMany(l => l.Issues).ToList();
                    var parsedIssueInfo = localIssue.FolderIssueInfo ?? localIssue.FileIssueInfo;

                    _eventAggregator.PublishEvent(new UntrackedDownloadCompletedEvent(newspaper, issues, issueFiles, parsedIssueInfo, sourcePath));
                }
            }

            foreach (var groupedTrackedDownload in importedTrackedDownload.GroupBy(i => i.TrackedDownload.DownloadItem.DownloadId).ToList())
            {
                var trackedDownload = groupedTrackedDownload.First().TrackedDownload;
                var importedNewspaper = groupedTrackedDownload.First().ImportResult.ImportDecision.LocalIssue.Newspaper;
                var outputPath = trackedDownload.ImportItem.OutputPath.FullPath;

                if (_diskProvider.FolderExists(outputPath))
                {
                    if (_downloadedIssuesImportService.ShouldDeleteFolder(
                            new DirectoryInfo(outputPath), importedNewspaper) &&
                        trackedDownload.DownloadItem.CanMoveFiles)
                    {
                        _diskProvider.DeleteFolder(outputPath, true);
                    }
                }

                var importedResults = groupedTrackedDownload.Select(c => c.ImportResult)
                    .Where(c => c.Result == ImportResultType.Imported)
                    .ToList();

                var allIssuesImported = importedResults
                                                                .SelectMany(c => c.ImportDecision.LocalIssue.Issues).Count() >=
                                                                    Math.Max(1, trackedDownload.RemoteIssue?.Issues?.Count ?? 1);

                if (allIssuesImported)
                {
                    var issueFiles = importedResults.Select(i => i.IssueFile).ToList();
                    var importedIssues = importedResults.SelectMany(i => i.ImportDecision.LocalIssue.Issues).ToList();

                    trackedDownload.State = TrackedDownloadState.Imported;
                    _eventAggregator.PublishEvent(new DownloadCompletedEvent(trackedDownload, importedNewspaper, importedIssues, issueFiles, importedResults.First().ImportDecision.LocalIssue.Release));
                }
            }
        }
    }
}
