using System;
using System.IO;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public class MoveNewspaperService : IExecute<MoveNewspaperCommand>, IExecute<BulkMoveNewspaperCommand>
    {
        private readonly INewspaperService _newspaperService;
        private readonly IBuildFileNames _filenameBuilder;
        private readonly IDiskProvider _diskProvider;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public MoveNewspaperService(INewspaperService newspaperService,
                                 IBuildFileNames filenameBuilder,
                                 IDiskProvider diskProvider,
                                 IDiskTransferService diskTransferService,
                                 IEventAggregator eventAggregator,
                                 Logger logger)
        {
            _newspaperService = newspaperService;
            _filenameBuilder = filenameBuilder;
            _diskProvider = diskProvider;
            _diskTransferService = diskTransferService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        private void MoveSingleNewspaper(Newspaper newspaper, string sourcePath, string destinationPath, int? index = null, int? total = null)
        {
            if (!sourcePath.IsPathValid(PathValidationType.CurrentOs))
            {
                _logger.Warn("Folder '{0}' for '{1}' is invalid, unable to move newspaper. Try moving files manually", sourcePath, newspaper.Title);
                UpdatePath(newspaper.Id, destinationPath);
                return;
            }

            if (!_diskProvider.FolderExists(sourcePath))
            {
                if (_diskProvider.FolderExists(destinationPath))
                {
                    _logger.Debug("Folder '{0}' for '{1}' does not exist, but '{2}' does, assuming the move already completed.", sourcePath, newspaper.Title, destinationPath);
                    UpdatePath(newspaper.Id, destinationPath);
                }
                else
                {
                    _logger.Warn("Folder '{0}' for '{1}' does not exist and '{2}' was not found either, updating the newspaper path anyway. Try moving files manually", sourcePath, newspaper.Title, destinationPath);
                    UpdatePath(newspaper.Id, destinationPath);
                }

                return;
            }

            if (index != null && total != null)
            {
                _logger.ProgressInfo("Moving {0} from '{1}' to '{2}' ({3}/{4})", newspaper.Title, sourcePath, destinationPath, index + 1, total);
            }
            else
            {
                _logger.ProgressInfo("Moving {0} from '{1}' to '{2}'", newspaper.Title, sourcePath, destinationPath);
            }

            if (sourcePath.PathEquals(destinationPath))
            {
                _logger.ProgressInfo("{0} is already in the specified location '{1}'.", newspaper, destinationPath);
                UpdatePath(newspaper.Id, destinationPath);
                return;
            }

            try
            {
                // Ensure the parent of the newspaper folder exists, this will often just be the root folder, but
                // in cases where people are using subfolders for first letter (etc) it may not yet exist.
                _diskProvider.CreateFolder(new DirectoryInfo(destinationPath).Parent.FullName);
                _diskTransferService.TransferFolder(sourcePath, destinationPath, TransferMode.Move);

                _logger.ProgressInfo("{0} moved successfully to {1}", newspaper.Title, destinationPath);

                UpdatePath(newspaper.Id, destinationPath);

                _eventAggregator.PublishEvent(new NewspaperMovedEvent(newspaper, sourcePath, destinationPath));
            }
            catch (IOException ex)
            {
                _logger.Error(ex, "Unable to move newspaper from '{0}' to '{1}'. Try moving files manually", sourcePath, destinationPath);

                UpdatePath(newspaper.Id, sourcePath);
            }
            catch (Exception)
            {
                UpdatePath(newspaper.Id, sourcePath);
                throw;
            }
        }

        private void UpdatePath(int newspaperId, string path)
        {
            var newspaper = _newspaperService.GetNewspaper(newspaperId);

            newspaper.Path = path;
            newspaper.PendingPath = null;
            _newspaperService.UpdateNewspaper(newspaper);
        }

        public void Execute(MoveNewspaperCommand message)
        {
            var newspaper = _newspaperService.GetNewspaper(message.NewspaperId);
            MoveSingleNewspaper(newspaper, message.SourcePath, message.DestinationPath);
        }

        public void Execute(BulkMoveNewspaperCommand message)
        {
            var newspaperToMove = message.Newspaper;
            var destinationRootFolder = message.DestinationRootFolder;

            _logger.ProgressInfo("Moving {0} newspaper to '{1}'", newspaperToMove.Count, destinationRootFolder);

            for (var index = 0; index < newspaperToMove.Count; index++)
            {
                var s = newspaperToMove[index];
                var newspaper = _newspaperService.GetNewspaper(s.NewspaperId);
                var destinationPath = Path.Combine(destinationRootFolder, _filenameBuilder.GetNewspaperFolder(newspaper));

                MoveSingleNewspaper(newspaper, s.SourcePath, destinationPath, index, newspaperToMove.Count);
            }

            _logger.ProgressInfo("Finished moving {0} newspaper to '{1}'", newspaperToMove.Count, destinationRootFolder);
        }
    }
}
