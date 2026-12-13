using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Extras
{
    public interface IExtraService
    {
        void MoveFilesAfterRename(Newspaper newspaper, IssueFile issueFile);
        void ImportIssue(LocalIssue localIssue, IssueFile issueFile, bool isReadOnly);
    }

    public class ExtraService : IExtraService,
                                IHandle<MediaCoversUpdatedEvent>,
                                IHandle<IssueFolderCreatedEvent>,
                                IHandle<NewspaperScannedEvent>,
                                IHandle<NewspaperRenamedEvent>,
                                IHandle<DownloadsProcessedEvent>
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly IIssueService _issueService;
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly List<IManageExtraFiles> _extraFileManagers;
        private readonly Dictionary<int, Newspaper> _newspaperWithImportedFiles;

        public ExtraService(IMediaFileService mediaFileService,
                            IIssueService issueService,
                            IDiskProvider diskProvider,
                            IConfigService configService,
                            IEnumerable<IManageExtraFiles> extraFileManagers,
                            Logger logger)
        {
            _mediaFileService = mediaFileService;
            _issueService = issueService;
            _diskProvider = diskProvider;
            _configService = configService;
            _extraFileManagers = extraFileManagers.OrderBy(e => e.Order).ToList();
            _newspaperWithImportedFiles = new Dictionary<int, Newspaper>();
        }

        public void ImportIssue(LocalIssue localIssue, IssueFile issueFile, bool isReadOnly)
        {
            ImportExtraFiles(localIssue, issueFile, isReadOnly);

            CreateAfterIssueImport(localIssue.Newspaper, issueFile);
        }

        private void ImportExtraFiles(LocalIssue localIssue, IssueFile issueFile, bool isReadOnly)
        {
            if (!_configService.ImportExtraFiles)
            {
                return;
            }

            var folderSearchOption = localIssue.FolderIssueInfo != null;

            var wantedExtensions = _configService.ExtraFileExtensions.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                                                     .Select(e => e.Trim(' ', '.')
                                                                     .Insert(0, "."))
                                                                     .ToList();

            var sourceFolder = _diskProvider.GetParentFolder(localIssue.Path);
            var files = _diskProvider.GetFiles(sourceFolder, folderSearchOption);
            var managedFiles = _extraFileManagers.Select((i) => new List<string>()).ToArray();

            foreach (var file in files)
            {
                var extension = Path.GetExtension(file);
                var matchingExtension = wantedExtensions.FirstOrDefault(e => e.Equals(extension));

                if (matchingExtension == null)
                {
                    continue;
                }

                for (var i = 0; i < _extraFileManagers.Count; i++)
                {
                    if (_extraFileManagers[i].CanImportFile(localIssue, issueFile, file, extension, isReadOnly))
                    {
                        managedFiles[i].Add(file);
                        break;
                    }
                }
            }

            for (var i = 0; i < _extraFileManagers.Count; i++)
            {
                _extraFileManagers[i].ImportFiles(localIssue, issueFile, managedFiles[i], isReadOnly);
            }
        }

        private void CreateAfterIssueImport(Newspaper newspaper, IssueFile issueFile)
        {
            lock (_newspaperWithImportedFiles)
            {
                _newspaperWithImportedFiles.TryAdd(newspaper.Id, newspaper);
            }

            foreach (var extraFileManager in _extraFileManagers)
            {
                extraFileManager.CreateAfterIssueImport(newspaper, issueFile);
            }
        }

        public void Handle(MediaCoversUpdatedEvent message)
        {
            if (message.Updated)
            {
                var newspaper = message.Newspaper;

                foreach (var extraFileManager in _extraFileManagers)
                {
                    extraFileManager.CreateAfterMediaCoverUpdate(newspaper);
                }
            }
        }

        public void Handle(NewspaperScannedEvent message)
        {
            var newspaper = message.Newspaper;
            var issueFiles = GetIssueFiles(newspaper.Id);

            foreach (var extraFileManager in _extraFileManagers)
            {
                extraFileManager.CreateAfterNewspaperScan(newspaper, issueFiles);
            }
        }

        public void Handle(IssueFolderCreatedEvent message)
        {
            var newspaper = message.Newspaper;

            foreach (var extraFileManager in _extraFileManagers)
            {
                extraFileManager.CreateAfterIssueFolder(newspaper, message.NewspaperFolder, message.SeasonFolder);
            }
        }

        public void MoveFilesAfterRename(Newspaper newspaper, IssueFile issueFile)
        {
            var issueFiles = new List<IssueFile> { issueFile };

            foreach (var extraFileManager in _extraFileManagers)
            {
                extraFileManager.MoveFilesAfterRename(newspaper, issueFiles);
            }
        }

        public void Handle(NewspaperRenamedEvent message)
        {
            var newspaper = message.Newspaper;
            var issueFiles = GetIssueFiles(newspaper.Id);

            foreach (var extraFileManager in _extraFileManagers)
            {
                extraFileManager.MoveFilesAfterRename(newspaper, issueFiles);
            }
        }

        public void Handle(DownloadsProcessedEvent message)
        {
            var allNewspaper = new List<Newspaper>();

            lock (_newspaperWithImportedFiles)
            {
                allNewspaper.AddRange(_newspaperWithImportedFiles.Values);

                _newspaperWithImportedFiles.Clear();
            }

            foreach (var newspaper in allNewspaper)
            {
                foreach (var extraFileManager in _extraFileManagers)
                {
                    extraFileManager.CreateAfterIssuesImported(newspaper);
                }
            }
        }

        private List<IssueFile> GetIssueFiles(int newspaperId)
        {
            var issueFiles = _mediaFileService.GetFilesByNewspaper(newspaperId);
            var issues = _issueService.GetIssueByNewspaper(newspaperId);

            foreach (var issueFile in issueFiles)
            {
                var localIssueFile = issueFile;
                issueFile.Issues = new List<Issue>(issues.Where(e => e.IssueFileId == localIssueFile.Id));
            }

            return issueFiles;
        }
    }
}
