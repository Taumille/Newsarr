using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMoveIssueFiles
    {
        IssueFile MoveIssueFile(IssueFile issueFile, Newspaper newspaper);
        IssueFile MoveIssueFile(IssueFile issueFile, LocalIssue localIssue);
        IssueFile CopyIssueFile(IssueFile issueFile, LocalIssue localIssue);
    }

    public class IssueFileMovingService : IMoveIssueFiles
    {
        private readonly IIssueService _issueService;
        private readonly IUpdateIssueFileService _updateIssueFileService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IDiskProvider _diskProvider;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly IImportScript _scriptImportDecider;
        private readonly IRootFolderService _rootFolderService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public IssueFileMovingService(IIssueService issueService,
                                IUpdateIssueFileService updateIssueFileService,
                                IBuildFileNames buildFileNames,
                                IDiskTransferService diskTransferService,
                                IDiskProvider diskProvider,
                                IMediaFileAttributeService mediaFileAttributeService,
                                IImportScript scriptImportDecider,
                                IRootFolderService rootFolderService,
                                IEventAggregator eventAggregator,
                                IConfigService configService,
                                Logger logger)
        {
            _issueService = issueService;
            _updateIssueFileService = updateIssueFileService;
            _buildFileNames = buildFileNames;
            _diskTransferService = diskTransferService;
            _diskProvider = diskProvider;
            _mediaFileAttributeService = mediaFileAttributeService;
            _scriptImportDecider = scriptImportDecider;
            _rootFolderService = rootFolderService;
            _eventAggregator = eventAggregator;
            _configService = configService;
            _logger = logger;
        }

        public IssueFile MoveIssueFile(IssueFile issueFile, Newspaper newspaper)
        {
            var issues = _issueService.GetIssuesByFileId(issueFile.Id);
            return MoveIssueFile(issueFile, newspaper, issues);
        }

        private IssueFile MoveIssueFile(IssueFile issueFile, Newspaper newspaper, List<Issue> issues)
        {
            var filePath = _buildFileNames.BuildFilePath(issues, newspaper, issueFile, Path.GetExtension(issueFile.RelativePath));

            EnsureIssueFolder(issueFile, newspaper, issues.Select(v => v.SeasonNumber).First(), filePath);

            _logger.Debug("Renaming issue file: {0} to {1}", issueFile, filePath);

            return TransferFile(issueFile, newspaper, issues, filePath, TransferMode.Move);
        }

        public IssueFile MoveIssueFile(IssueFile issueFile, LocalIssue localIssue)
        {
            var filePath = _buildFileNames.BuildFilePath(localIssue.Issues, localIssue.Newspaper, issueFile, Path.GetExtension(localIssue.Path), null, localIssue.CustomFormats);

            EnsureIssueFolder(issueFile, localIssue, filePath);

            _logger.Debug("Moving issue file: {0} to {1}", issueFile.Path, filePath);

            return TransferFile(issueFile, localIssue.Newspaper, localIssue.Issues, filePath, TransferMode.Move, localIssue);
        }

        public IssueFile CopyIssueFile(IssueFile issueFile, LocalIssue localIssue)
        {
            var filePath = _buildFileNames.BuildFilePath(localIssue.Issues, localIssue.Newspaper, issueFile, Path.GetExtension(localIssue.Path), null, localIssue.CustomFormats);

            EnsureIssueFolder(issueFile, localIssue, filePath);

            if (_configService.CopyUsingHardlinks)
            {
                _logger.Debug("Attempting to hardlink issue file: {0} to {1}", issueFile.Path, filePath);
                return TransferFile(issueFile, localIssue.Newspaper, localIssue.Issues, filePath, TransferMode.HardLinkOrCopy, localIssue);
            }

            _logger.Debug("Copying issue file: {0} to {1}", issueFile.Path, filePath);
            return TransferFile(issueFile, localIssue.Newspaper, localIssue.Issues, filePath, TransferMode.Copy, localIssue);
        }

        private IssueFile TransferFile(IssueFile issueFile, Newspaper newspaper, List<Issue> issues, string destinationFilePath, TransferMode mode, LocalIssue localIssue = null)
        {
            Ensure.That(issueFile, () => issueFile).IsNotNull();
            Ensure.That(newspaper, () => newspaper).IsNotNull();
            Ensure.That(destinationFilePath, () => destinationFilePath).IsValidPath(PathValidationType.CurrentOs);

            var issueFilePath = issueFile.Path ?? Path.Combine(newspaper.Path, issueFile.RelativePath);

            if (!_diskProvider.FileExists(issueFilePath))
            {
                throw new FileNotFoundException("Issue file path does not exist", issueFilePath);
            }

            if (issueFilePath == destinationFilePath)
            {
                throw new SameFilenameException("File not moved, source and destination are the same", issueFilePath);
            }

            issueFile.RelativePath = newspaper.Path.GetRelativePath(destinationFilePath);

            if (localIssue is not null)
            {
                localIssue.FileNameBeforeRename = issueFile.RelativePath;
            }

            if (localIssue is not null && _scriptImportDecider.TryImport(issueFilePath, destinationFilePath, localIssue, issueFile, mode) is var scriptImportDecision && scriptImportDecision != ScriptImportDecision.DeferMove)
            {
                if (scriptImportDecision == ScriptImportDecision.RenameRequested)
                {
                    try
                    {
                        MoveIssueFile(issueFile, newspaper, issueFile.Issues);
                    }
                    catch (SameFilenameException)
                    {
                        _logger.Debug("No rename was required. File already exists at destination.");
                    }
                }
            }
            else
            {
                _diskTransferService.TransferFile(issueFilePath, destinationFilePath, mode);
            }

            _updateIssueFileService.ChangeFileDateForFile(issueFile, newspaper, issues);

            try
            {
                _mediaFileAttributeService.SetFolderLastWriteTime(newspaper.Path, issueFile.DateAdded);

                if (newspaper.SeasonFolder)
                {
                    var seasonFolder = Path.GetDirectoryName(destinationFilePath);

                    _mediaFileAttributeService.SetFolderLastWriteTime(seasonFolder, issueFile.DateAdded);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to set last write time");
            }

            _mediaFileAttributeService.SetFilePermissions(destinationFilePath);

            return issueFile;
        }

        private void EnsureIssueFolder(IssueFile issueFile, LocalIssue localIssue, string filePath)
        {
            EnsureIssueFolder(issueFile, localIssue.Newspaper, localIssue.SeasonNumber, filePath);
        }

        private void EnsureIssueFolder(IssueFile issueFile, Newspaper newspaper, int seasonNumber, string filePath)
        {
            var issueFolder = Path.GetDirectoryName(filePath);
            var seasonFolder = _buildFileNames.BuildSeasonPath(newspaper, seasonNumber);
            var newspaperFolder = newspaper.Path;
            var rootFolder = _rootFolderService.GetBestRootFolderPath(newspaperFolder);

            if (rootFolder.IsNullOrWhiteSpace())
            {
                throw new RootFolderNotFoundException($"Root folder was not found, '{newspaperFolder}' is not a subdirectory of a defined root folder.");
            }

            if (!_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolder}' was not found.");
            }

            var changed = false;
            var newEvent = new IssueFolderCreatedEvent(newspaper, issueFile);

            if (!_diskProvider.FolderExists(newspaperFolder))
            {
                CreateFolder(newspaperFolder);
                newEvent.NewspaperFolder = newspaperFolder;
                changed = true;
            }

            if (newspaperFolder != seasonFolder && !_diskProvider.FolderExists(seasonFolder))
            {
                CreateFolder(seasonFolder);
                newEvent.SeasonFolder = seasonFolder;
                changed = true;
            }

            if (seasonFolder != issueFolder && !_diskProvider.FolderExists(issueFolder))
            {
                CreateFolder(issueFolder);
                newEvent.IssueFolder = issueFolder;
                changed = true;
            }

            if (changed)
            {
                _eventAggregator.PublishEvent(newEvent);
            }
        }

        private void CreateFolder(string directoryName)
        {
            Ensure.That(directoryName, () => directoryName).IsNotNullOrWhiteSpace();

            var parentFolder = new OsPath(directoryName).Directory.FullPath;
            if (!_diskProvider.FolderExists(parentFolder))
            {
                CreateFolder(parentFolder);
            }

            try
            {
                _diskProvider.CreateFolder(directoryName);
            }
            catch (IOException ex)
            {
                _logger.Error(ex, "Unable to create directory: {0}", directoryName);
            }

            _mediaFileAttributeService.SetFolderPermissions(directoryName);
        }
    }
}
