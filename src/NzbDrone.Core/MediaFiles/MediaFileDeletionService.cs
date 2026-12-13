using System;
using System.IO;
using System.Net;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDeleteMediaFiles
    {
        void DeleteIssueFile(Newspaper newspaper, IssueFile issueFile);
    }

    public class MediaFileDeletionService : IDeleteMediaFiles,
                                            IExecute<DeleteNewspaperFilesCommand>,
                                            IHandleAsync<NewspaperDeletedEvent>,
                                            IHandle<IssueFileDeletedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly INewspaperService _newspaperService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IConfigService _configService;
        private readonly ICommandResultReporter _commandResultReporter;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public MediaFileDeletionService(IDiskProvider diskProvider,
                                        IRecycleBinProvider recycleBinProvider,
                                        IMediaFileService mediaFileService,
                                        INewspaperService newspaperService,
                                        IRootFolderService rootFolderService,
                                        IConfigService configService,
                                        ICommandResultReporter commandResultReporter,
                                        IEventAggregator eventAggregator,
                                        Logger logger)
        {
            _diskProvider = diskProvider;
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _newspaperService = newspaperService;
            _rootFolderService = rootFolderService;
            _configService = configService;
            _commandResultReporter = commandResultReporter;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void DeleteIssueFile(Newspaper newspaper, IssueFile issueFile)
        {
            var fullPath = Path.Combine(newspaper.Path, issueFile.RelativePath);
            var rootFolder = _rootFolderService.GetBestRootFolderPath(newspaper.Path);

            if (!_diskProvider.FolderExists(rootFolder))
            {
                _logger.Warn("Newspaper' root folder ({0}) doesn't exist.", rootFolder);
                throw new NzbDroneClientException(HttpStatusCode.Conflict, "Newspaper' root folder ({0}) doesn't exist.", rootFolder);
            }

            if (_diskProvider.GetDirectories(rootFolder).Empty())
            {
                _logger.Warn("Newspaper' root folder ({0}) is empty.", rootFolder);
                throw new NzbDroneClientException(HttpStatusCode.Conflict, "Newspaper' root folder ({0}) is empty.", rootFolder);
            }

            if (_diskProvider.FolderExists(newspaper.Path) && _diskProvider.FileExists(fullPath))
            {
                _logger.Info("Deleting issue file: {0}", fullPath);

                var subfolder = _diskProvider.GetParentFolder(newspaper.Path).GetRelativePath(_diskProvider.GetParentFolder(fullPath));

                try
                {
                    _recycleBinProvider.DeleteFile(fullPath, subfolder);
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Unable to delete issue file");
                    throw new NzbDroneClientException(HttpStatusCode.InternalServerError, "Unable to delete issue file");
                }
            }

            // Delete the issue file from the database to clean it up even if the file was already deleted
            _mediaFileService.Delete(issueFile, DeleteMediaFileReason.Manual);

            _eventAggregator.PublishEvent(new DeleteCompletedEvent());
        }

        public void Execute(DeleteNewspaperFilesCommand message)
        {
            foreach (var newspaperId in message.NewspaperIds)
            {
                try
                {
                    var newspaper = _newspaperService.GetNewspaper(newspaperId);
                    var mediaFiles = _mediaFileService.GetFilesByNewspaper(newspaperId);

                    _logger.ProgressDebug("{0}: Deleting issue files", newspaper.Title);

                    if (mediaFiles.Count == 0)
                    {
                        _logger.Debug("No files found for newspaper: {0}", newspaper.Title);
                        continue;
                    }

                    var rootFolder = _rootFolderService.GetBestRootFolderPath(newspaper.Path);

                    if (!_diskProvider.FolderExists(rootFolder))
                    {
                        _logger.Warn("Newspaper' root folder ({0}) doesn't exist.", rootFolder);
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                        continue;
                    }

                    if (_diskProvider.GetDirectories(rootFolder).Empty())
                    {
                        _logger.Warn("Newspaper' root folder ({0}) is empty.", rootFolder);
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                        continue;
                    }

                    if (!_diskProvider.FolderExists(newspaper.Path))
                    {
                        _logger.Warn("Newspaper' folder ({0}) does not exist.", newspaper.Path);
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                        continue;
                    }

                    foreach (var issueFile in mediaFiles)
                    {
                        var fullPath = Path.Combine(newspaper.Path, issueFile.RelativePath);

                        if (_diskProvider.FileExists(fullPath))
                        {
                            _logger.Info("Deleting issue file: {0}", fullPath);

                            var subfolder = _diskProvider.GetParentFolder(newspaper.Path).GetRelativePath(_diskProvider.GetParentFolder(fullPath));

                            try
                            {
                                _recycleBinProvider.DeleteFile(fullPath, subfolder);
                            }
                            catch (Exception e)
                            {
                                _logger.Error(e, "Unable to delete issue file");
                                _commandResultReporter.Report(CommandResult.Indeterminate);
                                continue;
                            }

                            _mediaFileService.Delete(issueFile, DeleteMediaFileReason.Manual);
                        }
                    }

                    _logger.ProgressDebug("{0}: Deleted issue files", newspaper.Title);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to delete files for newspaper with ID: {0}", newspaperId);
                    _commandResultReporter.Report(CommandResult.Indeterminate);
                }
            }
        }

        public void HandleAsync(NewspaperDeletedEvent message)
        {
            if (message.DeleteFiles)
            {
                var allNewspaper = _newspaperService.GetAllNewspaperPaths();

                foreach (var newspaper in message.Newspaper)
                {
                    foreach (var s in allNewspaper)
                    {
                        if (s.Key == newspaper.Id)
                        {
                            continue;
                        }

                        if (newspaper.Path.IsParentPath(s.Value))
                        {
                            _logger.Error("Newspaper path: '{0}' is a parent of another newspaper, not deleting files.", newspaper.Path);
                            return;
                        }

                        if (newspaper.Path.PathEquals(s.Value))
                        {
                            _logger.Error("Newspaper path: '{0}' is the same as another newspaper, not deleting files.", newspaper.Path);
                            return;
                        }
                    }

                    if (_diskProvider.FolderExists(newspaper.Path))
                    {
                        _recycleBinProvider.DeleteFolder(newspaper.Path);
                    }

                    _eventAggregator.PublishEvent(new DeleteCompletedEvent());
                }
            }
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(IssueFileDeletedEvent message)
        {
            if (!_configService.DeleteEmptyFolders || message.Reason == DeleteMediaFileReason.MissingFromDisk)
            {
                return;
            }

            var newspaper = message.IssueFile.Newspaper.Value;
            var newspaperPath = newspaper.Path;
            var folder = message.IssueFile.Path.GetParentPath();

            while (newspaperPath.IsParentPath(folder))
            {
                if (_diskProvider.FolderExists(folder))
                {
                    _diskProvider.RemoveEmptySubfolders(folder);
                }

                folder = folder.GetParentPath();
            }

            _diskProvider.RemoveEmptySubfolders(newspaperPath);

            if (_diskProvider.FolderEmpty(newspaperPath))
            {
                _diskProvider.DeleteFolder(newspaperPath, true);
            }
        }
    }
}
