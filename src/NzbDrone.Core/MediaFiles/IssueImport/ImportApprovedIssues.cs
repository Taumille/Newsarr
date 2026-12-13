using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Extras;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.IssueImport
{
    public interface IImportApprovedIssues
    {
        List<ImportResult> Import(List<ImportDecision> decisions, bool newDownload, DownloadClientItem downloadClientItem = null, ImportMode importMode = ImportMode.Auto);
    }

    public class ImportApprovedIssues : IImportApprovedIssues
    {
        private readonly IUpgradeMediaFiles _issueFileUpgrader;
        private readonly IMediaFileService _mediaFileService;
        private readonly IExtraService _extraService;
        private readonly IExistingExtraFiles _existingExtraFiles;
        private readonly IDiskProvider _diskProvider;
        private readonly IHistoryService _historyService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public ImportApprovedIssues(IUpgradeMediaFiles issueFileUpgrader,
                                      IMediaFileService mediaFileService,
                                      IExtraService extraService,
                                      IExistingExtraFiles existingExtraFiles,
                                      IDiskProvider diskProvider,
                                      IHistoryService historyService,
                                      IEventAggregator eventAggregator,
                                      IManageCommandQueue commandQueueManager,
                                      Logger logger)
        {
            _issueFileUpgrader = issueFileUpgrader;
            _mediaFileService = mediaFileService;
            _extraService = extraService;
            _existingExtraFiles = existingExtraFiles;
            _diskProvider = diskProvider;
            _historyService = historyService;
            _eventAggregator = eventAggregator;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        public List<ImportResult> Import(List<ImportDecision> decisions, bool newDownload, DownloadClientItem downloadClientItem = null, ImportMode importMode = ImportMode.Auto)
        {
            var qualifiedImports = decisions
                .Where(decision => decision.Approved)
                .GroupBy(decision => decision.LocalIssue.Newspaper.Id)
                .SelectMany(group => group
                    .OrderByDescending(decision => decision.LocalIssue.Quality, new QualityModelComparer(group.First().LocalIssue.Newspaper.QualityProfile))
                    .ThenByDescending(decision => decision.LocalIssue.Size))
                .ToList();

            var importResults = new List<ImportResult>();

            foreach (var importDecision in qualifiedImports.OrderBy(e => e.LocalIssue.Issues.Select(issue => issue.IssueNumber).MinOrDefault())
                                                           .ThenByDescending(e => e.LocalIssue.Size))
            {
                var localIssue = importDecision.LocalIssue;
                var oldFiles = new List<DeletedIssueFile>();

                try
                {
                    // check if already imported
                    if (importResults.SelectMany(r => r.ImportDecision.LocalIssue.Issues)
                                         .Select(e => e.Id)
                                         .Intersect(localIssue.Issues.Select(e => e.Id))
                                         .Any())
                    {
                        importResults.Add(new ImportResult(importDecision, "Issue has already been imported"));
                        continue;
                    }

                    var issueFile = localIssue.ToIssueFile();
                    issueFile.Size = _diskProvider.GetFileSize(localIssue.Path);

                    if (downloadClientItem?.DownloadId.IsNotNullOrWhiteSpace() == true)
                    {
                        var grabHistory = _historyService.FindByDownloadId(downloadClientItem.DownloadId)
                            .OrderByDescending(h => h.Date)
                            .FirstOrDefault(h => h.EventType == IssueHistoryEventType.Grabbed);

                        if (Enum.TryParse(grabHistory?.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags flags))
                        {
                            issueFile.IndexerFlags = flags;
                        }

                        // Prefer the release type from the grabbed history
                        if (Enum.TryParse(grabHistory?.Data.GetValueOrDefault("releaseType"), true, out ReleaseType releaseType) &&
                            releaseType != ReleaseType.Unknown)
                        {
                            issueFile.ReleaseType = releaseType;
                        }
                    }

                    bool copyOnly;
                    switch (importMode)
                    {
                        default:
                        case ImportMode.Auto:
                            copyOnly = downloadClientItem is { CanMoveFiles: false };
                            break;
                        case ImportMode.Move:
                            copyOnly = false;
                            break;
                        case ImportMode.Copy:
                            copyOnly = true;
                            break;
                    }

                    if (newDownload)
                    {
                        if (downloadClientItem is { OutputPath.IsEmpty: false })
                        {
                            var outputDirectory = downloadClientItem.OutputPath.Directory.ToString();

                            if (outputDirectory.IsParentPath(localIssue.Path))
                            {
                                issueFile.OriginalFilePath = outputDirectory.GetRelativePath(localIssue.Path);
                            }
                        }

                        oldFiles = _issueFileUpgrader.UpgradeIssueFile(issueFile, localIssue, copyOnly).OldFiles;
                    }
                    else
                    {
                        // Delete existing files from the DB mapped to this path
                        var previousFiles = _mediaFileService.GetFilesWithRelativePath(localIssue.Newspaper.Id, issueFile.RelativePath);

                        foreach (var previousFile in previousFiles)
                        {
                            _mediaFileService.Delete(previousFile, DeleteMediaFileReason.ManualOverride);
                        }
                    }

                    issueFile = _mediaFileService.Add(issueFile);
                    importResults.Add(new ImportResult(importDecision, issueFile));

                    if (newDownload)
                    {
                        if (localIssue.ScriptImported)
                        {
                            _existingExtraFiles.ImportExtraFiles(localIssue.Newspaper, localIssue.PossibleExtraFiles, localIssue.FileNameBeforeRename);

                            if (localIssue.FileNameBeforeRename != issueFile.RelativePath)
                            {
                                _extraService.MoveFilesAfterRename(localIssue.Newspaper, issueFile);
                            }
                        }

                        if (!localIssue.ScriptImported || localIssue.ShouldImportExtras)
                        {
                            _extraService.ImportIssue(localIssue, issueFile, copyOnly);
                        }
                    }

                    _eventAggregator.PublishEvent(new IssueImportedEvent(localIssue, issueFile, oldFiles, newDownload, downloadClientItem));
                }
                catch (RootFolderNotFoundException e)
                {
                    _logger.Warn(e, "Couldn't import issue " + localIssue);
                    _eventAggregator.PublishEvent(new IssueImportFailedEvent(e, localIssue, newDownload, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import issue, Root folder missing."));
                }
                catch (DestinationAlreadyExistsException e)
                {
                    _logger.Warn(e, "Couldn't import issue " + localIssue);
                    importResults.Add(new ImportResult(importDecision, "Failed to import issue, Destination already exists."));

                    _commandQueueManager.Push(new RescanNewspaperCommand(localIssue.Newspaper.Id));
                }
                catch (RecycleBinException e)
                {
                    _logger.Warn(e, "Couldn't import issue " + localIssue);
                    _eventAggregator.PublishEvent(new IssueImportFailedEvent(e, localIssue, newDownload, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import issue, unable to move existing file to the Recycle Bin."));
                }
                catch (UnauthorizedAccessException e)
                {
                    _logger.Warn(e, "Couldn't import issue " + localIssue);
                    _eventAggregator.PublishEvent(new IssueImportFailedEvent(e, localIssue, newDownload, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import issue due to permission issues.", e.Message));
                }
                catch (Exception e)
                {
                    _logger.Warn(e, "Couldn't import issue " + localIssue);
                    importResults.Add(new ImportResult(importDecision, "Failed to import issue", e.Message));
                }
            }

            // Adding all the rejected decisions
            importResults.AddRange(decisions.Where(c => !c.Approved)
                                            .Select(d => new ImportResult(d, d.Rejections.Select(r => r.Message).ToArray())));

            return importResults;
        }
    }
}
