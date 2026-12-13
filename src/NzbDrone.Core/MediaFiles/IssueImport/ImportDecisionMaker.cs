using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles.IssueImport.Aggregation;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.IssueImport
{
    public interface IMakeImportDecision
    {
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Newspaper newspaper);
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Newspaper newspaper, bool filterExistingFiles);
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Newspaper newspaper, DownloadClientItem downloadClientItem, ParsedIssueInfo downloadClientItemInfo, ParsedIssueInfo folderInfo, bool sceneSource);
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Newspaper newspaper, DownloadClientItem downloadClientItem, ParsedIssueInfo downloadClientItemInfo, ParsedIssueInfo folderInfo, bool sceneSource, bool filterExistingFiles);
        ImportDecision GetDecision(LocalIssue localIssue, DownloadClientItem downloadClientItem);
    }

    public class ImportDecisionMaker : IMakeImportDecision
    {
        private readonly IEnumerable<IImportDecisionEngineSpecification> _specifications;
        private readonly IMediaFileService _mediaFileService;
        private readonly IAggregationService _aggregationService;
        private readonly IDiskProvider _diskProvider;
        private readonly IDetectSample _detectSample;
        private readonly ITrackedDownloadService _trackedDownloadService;
        private readonly ILocalIssueCustomFormatCalculationService _formatCalculator;
        private readonly Logger _logger;

        public ImportDecisionMaker(IEnumerable<IImportDecisionEngineSpecification> specifications,
                                   IMediaFileService mediaFileService,
                                   IAggregationService aggregationService,
                                   IDiskProvider diskProvider,
                                   IDetectSample detectSample,
                                   ITrackedDownloadService trackedDownloadService,
                                   ILocalIssueCustomFormatCalculationService formatCalculator,
                                   Logger logger)
        {
            _specifications = specifications;
            _mediaFileService = mediaFileService;
            _aggregationService = aggregationService;
            _diskProvider = diskProvider;
            _detectSample = detectSample;
            _trackedDownloadService = trackedDownloadService;
            _formatCalculator = formatCalculator;
            _logger = logger;
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Newspaper newspaper)
        {
            return GetImportDecisions(videoFiles, newspaper, false);
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Newspaper newspaper, bool filterExistingFiles)
        {
            return GetImportDecisions(videoFiles, newspaper, null, null, null, false, filterExistingFiles);
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Newspaper newspaper, DownloadClientItem downloadClientItem, ParsedIssueInfo downloadClientItemInfo, ParsedIssueInfo folderInfo, bool sceneSource)
        {
            return GetImportDecisions(videoFiles, newspaper, downloadClientItem, downloadClientItemInfo, folderInfo, sceneSource, true);
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Newspaper newspaper, DownloadClientItem downloadClientItem, ParsedIssueInfo downloadClientItemInfo, ParsedIssueInfo folderInfo, bool sceneSource, bool filterExistingFiles)
        {
            var newFiles = filterExistingFiles ? _mediaFileService.FilterExistingFiles(videoFiles.ToList(), newspaper) : videoFiles.ToList();

            _logger.Debug("Analyzing {0}/{1} files.", newFiles.Count, videoFiles.Count);

            // If not importing from a scene source (newspaper folder for example), then assume all files are not samples
            // to avoid using media info on every file needlessly (especially if Analyse Media Files is disabled).
            var nonSampleVideoFileCount = sceneSource ? GetNonSampleVideoFileCount(newFiles, newspaper, downloadClientItemInfo, folderInfo) : videoFiles.Count;

            var decisions = new List<ImportDecision>();

            foreach (var file in newFiles)
            {
                var localIssue = new LocalIssue
                {
                    Newspaper = newspaper,
                    DownloadClientIssueInfo = downloadClientItemInfo,
                    DownloadItem = downloadClientItem,
                    FolderIssueInfo = folderInfo,
                    Path = file,
                    SceneSource = sceneSource,
                    ExistingFile = newspaper.Path.IsParentPath(file),
                    OtherVideoFiles = nonSampleVideoFileCount > 1
                };

                decisions.AddIfNotNull(GetDecision(localIssue, downloadClientItem, nonSampleVideoFileCount > 1));
            }

            return decisions;
        }

        public ImportDecision GetDecision(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            var reasons = _specifications.Select(c => EvaluateSpec(c, localIssue, downloadClientItem))
                                         .Where(c => c != null);

            return new ImportDecision(localIssue, reasons.ToArray());
        }

        private ImportDecision GetDecision(LocalIssue localIssue, DownloadClientItem downloadClientItem, bool otherFiles)
        {
            ImportDecision decision = null;

            try
            {
                var fileIssueInfo = Parser.Parser.ParsePath(localIssue.Path);

                localIssue.FileIssueInfo = fileIssueInfo;
                localIssue.Size = _diskProvider.GetFileSize(localIssue.Path);
                localIssue.ReleaseType = localIssue.DownloadClientIssueInfo?.ReleaseType ??
                                           localIssue.FolderIssueInfo?.ReleaseType ??
                                           localIssue.FileIssueInfo?.ReleaseType ??
                                           ReleaseType.Unknown;

                _aggregationService.Augment(localIssue, downloadClientItem);

                if (localIssue.Issues.Empty())
                {
                    if (IsPartialSeason(localIssue))
                    {
                        decision = new ImportDecision(localIssue, new ImportRejection(ImportRejectionReason.PartialSeason, "Partial season packs are not supported"));
                    }
                    else if (IsSeasonExtra(localIssue))
                    {
                        decision = new ImportDecision(localIssue, new ImportRejection(ImportRejectionReason.SeasonExtra, "Extras are not supported"));
                    }
                    else
                    {
                        decision = new ImportDecision(localIssue, new ImportRejection(ImportRejectionReason.InvalidSeasonOrIssue, "Invalid season or issue"));
                    }
                }
                else
                {
                    if (downloadClientItem?.DownloadId.IsNotNullOrWhiteSpace() == true)
                    {
                        var trackedDownload = _trackedDownloadService.Find(downloadClientItem.DownloadId);

                        if (trackedDownload?.RemoteIssue?.Release?.IndexerFlags != null)
                        {
                            localIssue.IndexerFlags = trackedDownload.RemoteIssue.Release.IndexerFlags;
                        }
                    }

                    _formatCalculator.UpdateIssueCustomFormats(localIssue);

                    decision = GetDecision(localIssue, downloadClientItem);
                }
            }
            catch (AugmentingFailedException)
            {
                decision = new ImportDecision(localIssue, new ImportRejection(ImportRejectionReason.UnableToParse, "Unable to parse file"));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Couldn't import file. {0}", localIssue.Path);

                decision = new ImportDecision(localIssue, new ImportRejection(ImportRejectionReason.Error, "Unexpected error processing file"));
            }

            if (decision == null)
            {
                _logger.Error("Unable to make a decision on {0}", localIssue.Path);
            }
            else if (decision.Rejections.Any())
            {
                _logger.Debug("File rejected for the following reasons: {0}", string.Join(", ", decision.Rejections));
            }
            else
            {
                _logger.Debug("File accepted");
            }

            return decision;
        }

        private ImportRejection EvaluateSpec(IImportDecisionEngineSpecification spec, LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            try
            {
                var result = spec.IsSatisfiedBy(localIssue, downloadClientItem);

                if (!result.Accepted)
                {
                    return new ImportRejection(result.Reason, result.Message);
                }
            }
            catch (Exception e)
            {
                // e.Data.Add("report", remoteIssue.Report.ToJson());
                // e.Data.Add("parsed", remoteIssue.ParsedIssueInfo.ToJson());
                _logger.Error(e, "Couldn't evaluate decision on {0}", localIssue.Path);
                return new ImportRejection(ImportRejectionReason.DecisionError, $"{spec.GetType().Name}: {e.Message}");
            }

            return null;
        }

        private int GetNonSampleVideoFileCount(List<string> videoFiles, Newspaper newspaper, ParsedIssueInfo downloadClientItemInfo, ParsedIssueInfo folderInfo)
        {
            var isPossibleSpecialIssue = downloadClientItemInfo?.IsPossibleSpecialIssue ?? false;

            // If we might already have a special, don't try to get it from the folder info.
            isPossibleSpecialIssue = isPossibleSpecialIssue || (folderInfo?.IsPossibleSpecialIssue ?? false);

            return videoFiles.Count(file =>
            {
                var sample = _detectSample.IsSample(newspaper, file, isPossibleSpecialIssue);

                if (sample == DetectSampleResult.Sample)
                {
                    return false;
                }

                return true;
            });
        }

        private bool IsPartialSeason(LocalIssue localIssue)
        {
            var downloadClientIssueInfo = localIssue.DownloadClientIssueInfo;
            var folderIssueInfo = localIssue.FolderIssueInfo;
            var fileIssueInfo = localIssue.FileIssueInfo;

            if (downloadClientIssueInfo != null && downloadClientIssueInfo.IsPartialSeason)
            {
                return true;
            }

            if (folderIssueInfo != null && folderIssueInfo.IsPartialSeason)
            {
                return true;
            }

            if (fileIssueInfo != null && fileIssueInfo.IsPartialSeason)
            {
                return true;
            }

            return false;
        }

        private bool IsSeasonExtra(LocalIssue localIssue)
        {
            var downloadClientIssueInfo = localIssue.DownloadClientIssueInfo;
            var folderIssueInfo = localIssue.FolderIssueInfo;
            var fileIssueInfo = localIssue.FileIssueInfo;

            if (downloadClientIssueInfo != null && downloadClientIssueInfo.IsSeasonExtra)
            {
                return true;
            }

            if (folderIssueInfo != null && folderIssueInfo.IsSeasonExtra)
            {
                return true;
            }

            if (fileIssueInfo != null && fileIssueInfo.IsSeasonExtra)
            {
                return true;
            }

            return false;
        }
    }
}
