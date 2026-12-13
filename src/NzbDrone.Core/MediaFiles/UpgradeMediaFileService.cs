using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUpgradeMediaFiles
    {
        IssueFileMoveResult UpgradeIssueFile(IssueFile issueFile, LocalIssue localIssue, bool copyOnly = false);
    }

    public class UpgradeMediaFileService : IUpgradeMediaFiles
    {
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveIssueFiles _issueFileMover;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public UpgradeMediaFileService(IRecycleBinProvider recycleBinProvider,
                                       IMediaFileService mediaFileService,
                                       IMoveIssueFiles issueFileMover,
                                       IDiskProvider diskProvider,
                                       Logger logger)
        {
            _recycleBinProvider = recycleBinProvider;
            _mediaFileService = mediaFileService;
            _issueFileMover = issueFileMover;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public IssueFileMoveResult UpgradeIssueFile(IssueFile issueFile, LocalIssue localIssue, bool copyOnly = false)
        {
            var moveFileResult = new IssueFileMoveResult();
            var existingFiles = localIssue.Issues
                                            .Where(e => e.IssueFileId > 0)
                                            .Select(e => e.IssueFile.Value)
                                            .Where(e => e != null)
                                            .GroupBy(e => e.Id)
                                            .ToList();

            var rootFolder = _diskProvider.GetParentFolder(localIssue.Newspaper.Path);

            // If there are existing issue files and the root folder is missing, throw, so the old file isn't left behind during the import process.
            if (existingFiles.Any() && !_diskProvider.FolderExists(rootFolder))
            {
                throw new RootFolderNotFoundException($"Root folder '{rootFolder}' was not found.");
            }

            foreach (var existingFile in existingFiles)
            {
                var file = existingFile.First();
                var issueFilePath = Path.Combine(localIssue.Newspaper.Path, file.RelativePath);
                var subfolder = rootFolder.GetRelativePath(_diskProvider.GetParentFolder(issueFilePath));
                string recycleBinPath = null;

                if (_diskProvider.FileExists(issueFilePath))
                {
                    _logger.Debug("Removing existing issue file: {0}", file);
                    recycleBinPath = _recycleBinProvider.DeleteFile(issueFilePath, subfolder);
                }
                else
                {
                    _logger.Warn("Existing issue file missing from disk: {0}", issueFilePath);
                }

                moveFileResult.OldFiles.Add(new DeletedIssueFile(file, recycleBinPath));
                _mediaFileService.Delete(file, DeleteMediaFileReason.Upgrade);
            }

            localIssue.OldFiles = moveFileResult.OldFiles;

            if (copyOnly)
            {
                moveFileResult.IssueFile = _issueFileMover.CopyIssueFile(issueFile, localIssue);
            }
            else
            {
                moveFileResult.IssueFile = _issueFileMover.MoveIssueFile(issueFile, localIssue);
            }

            return moveFileResult;
        }
    }
}
