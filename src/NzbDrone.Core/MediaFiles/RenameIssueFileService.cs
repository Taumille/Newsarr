using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IRenameIssueFileService
    {
        List<RenameIssueFilePreview> GetRenamePreviews(int newspaperId);
        List<RenameIssueFilePreview> GetRenamePreviews(int newspaperId, int seasonNumber);
        List<RenameIssueFilePreview> GetRenamePreviews(List<int> newspaperIds);
    }

    public class RenameIssueFileService : IRenameIssueFileService,
                                            IExecute<RenameFilesCommand>,
                                            IExecute<RenameNewspaperCommand>
    {
        private readonly INewspaperService _newspaperService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMoveIssueFiles _issueFileMover;
        private readonly IEventAggregator _eventAggregator;
        private readonly IIssueService _issueService;
        private readonly IBuildFileNames _filenameBuilder;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public RenameIssueFileService(INewspaperService newspaperService,
                                        IMediaFileService mediaFileService,
                                        IMoveIssueFiles issueFileMover,
                                        IEventAggregator eventAggregator,
                                        IIssueService issueService,
                                        IBuildFileNames filenameBuilder,
                                        IDiskProvider diskProvider,
                                        Logger logger)
        {
            _newspaperService = newspaperService;
            _mediaFileService = mediaFileService;
            _issueFileMover = issueFileMover;
            _eventAggregator = eventAggregator;
            _issueService = issueService;
            _filenameBuilder = filenameBuilder;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public List<RenameIssueFilePreview> GetRenamePreviews(int newspaperId)
        {
            var newspaper = _newspaperService.GetNewspaper(newspaperId);
            var issues = _issueService.GetIssueByNewspaper(newspaperId);
            var files = _mediaFileService.GetFilesByNewspaper(newspaperId);

            return GetPreviews(newspaper, issues, files)
                .OrderByDescending(e => e.SeasonNumber)
                .ThenByDescending(e => e.IssueNumbers.First())
                .ToList();
        }

        public List<RenameIssueFilePreview> GetRenamePreviews(int newspaperId, int seasonNumber)
        {
            var newspaper = _newspaperService.GetNewspaper(newspaperId);
            var issues = _issueService.GetIssuesBySeason(newspaperId, seasonNumber);
            var files = _mediaFileService.GetFilesBySeason(newspaperId, seasonNumber);

            return GetPreviews(newspaper, issues, files)
                .OrderByDescending(e => e.IssueNumbers.First()).ToList();
        }

        public List<RenameIssueFilePreview> GetRenamePreviews(List<int> newspaperIds)
        {
            var newspaperList = _newspaperService.GetNewspaper(newspaperIds);
            var issuesList = _issueService.GetIssuesByNewspaper(newspaperIds).ToLookup(e => e.NewspaperId);
            var filesList = _mediaFileService.GetFilesByNewspaperIds(newspaperIds).ToLookup(f => f.NewspaperId);

            return newspaperList.SelectMany(newspaper =>
                {
                    var issues = issuesList[newspaper.Id].ToList();
                    var files = filesList[newspaper.Id].ToList();

                    return GetPreviews(newspaper, issues, files);
                })
                .OrderByDescending(e => e.NewspaperId)
                .ThenByDescending(e => e.SeasonNumber)
                .ThenByDescending(e => e.IssueNumbers.First())
                .ToList();
        }

        private IEnumerable<RenameIssueFilePreview> GetPreviews(Newspaper newspaper, List<Issue> issues, List<IssueFile> files)
        {
            foreach (var f in files)
            {
                var file = f;
                var issuesInFile = issues.Where(e => e.IssueFileId == file.Id).ToList();
                var issueFilePath = Path.Combine(newspaper.Path, file.RelativePath);

                if (!issuesInFile.Any())
                {
                    _logger.Warn("File ({0}) is not linked to any issues", issueFilePath);
                    continue;
                }

                var seasonNumber = issuesInFile.First().SeasonNumber;
                var newPath = _filenameBuilder.BuildFilePath(issuesInFile, newspaper, file, Path.GetExtension(issueFilePath));

                if (!issueFilePath.PathEquals(newPath, StringComparison.Ordinal))
                {
                    yield return new RenameIssueFilePreview
                    {
                        NewspaperId = newspaper.Id,
                        SeasonNumber = seasonNumber,
                        IssueNumbers = issuesInFile.Select(e => e.IssueNumber).ToList(),
                        IssueFileId = file.Id,
                        ExistingPath = file.RelativePath,
                        NewPath = newspaper.Path.GetRelativePath(newPath)
                    };
                }
            }
        }

        private List<RenamedIssueFile> RenameFiles(List<IssueFile> issueFiles, Newspaper newspaper)
        {
            var renamed = new List<RenamedIssueFile>();

            foreach (var issueFile in issueFiles)
            {
                var previousRelativePath = issueFile.RelativePath;
                var previousPath = Path.Combine(newspaper.Path, issueFile.RelativePath);

                try
                {
                    _logger.Debug("Renaming issue file: {0}", issueFile);
                    _issueFileMover.MoveIssueFile(issueFile, newspaper);

                    _mediaFileService.Update(issueFile);

                    renamed.Add(new RenamedIssueFile
                                {
                                    IssueFile = issueFile,
                                    PreviousRelativePath = previousRelativePath,
                                    PreviousPath = previousPath
                                });

                    _logger.Debug("Renamed issue file: {0}", issueFile);

                    _eventAggregator.PublishEvent(new IssueFileRenamedEvent(newspaper, issueFile, previousPath));
                }
                catch (FileAlreadyExistsException ex)
                {
                    _logger.Warn("File not renamed, there is already a file at the destination: {0}", ex.Filename);
                }
                catch (SameFilenameException ex)
                {
                    _logger.Debug("File not renamed, source and destination are the same: {0}", ex.Filename);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Failed to rename file {0}", previousPath);
                }
            }

            if (renamed.Any())
            {
                _diskProvider.RemoveEmptySubfolders(newspaper.Path);

                _eventAggregator.PublishEvent(new NewspaperRenamedEvent(newspaper, renamed));
            }

            return renamed;
        }

        public void Execute(RenameFilesCommand message)
        {
            var newspaper = _newspaperService.GetNewspaper(message.NewspaperId);
            var issueFiles = _mediaFileService.Get(message.Files);

            _logger.ProgressInfo("Renaming {0} files for {1}", issueFiles.Count, newspaper.Title);
            var renamedFiles = RenameFiles(issueFiles, newspaper);
            _logger.ProgressInfo("{0} selected issue files renamed for {1}", renamedFiles.Count, newspaper.Title);

            _eventAggregator.PublishEvent(new RenameCompletedEvent());
        }

        public void Execute(RenameNewspaperCommand message)
        {
            _logger.Debug("Renaming all files for selected newspaper");
            var newspaperToRename = _newspaperService.GetNewspaper(message.NewspaperIds);

            foreach (var newspaper in newspaperToRename)
            {
                var issueFiles = _mediaFileService.GetFilesByNewspaper(newspaper.Id);
                _logger.ProgressInfo("Renaming all files in newspaper: {0}", newspaper.Title);
                var renamedFiles = RenameFiles(issueFiles, newspaper);
                _logger.ProgressInfo("{0} issue files renamed for {1}", renamedFiles.Count, newspaper.Title);
            }

            _eventAggregator.PublishEvent(new RenameCompletedEvent());
        }
    }
}
