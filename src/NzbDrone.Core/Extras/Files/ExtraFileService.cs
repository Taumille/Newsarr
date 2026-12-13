using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Extras.Files
{
    public interface IExtraFileService<TExtraFile>
        where TExtraFile : ExtraFile, new()
    {
        List<TExtraFile> GetFilesByNewspaper(int newspaperId);
        List<TExtraFile> GetFilesByIssueFile(int issueFileId);
        TExtraFile FindByPath(int newspaperId, string path);
        void Upsert(TExtraFile extraFile);
        void Upsert(List<TExtraFile> extraFiles);
        void Delete(int id);
        void DeleteMany(IEnumerable<int> ids);
    }

    public abstract class ExtraFileService<TExtraFile> : IExtraFileService<TExtraFile>,
                                                         IHandleAsync<NewspaperDeletedEvent>,
                                                         IHandle<IssueFileDeletedEvent>
        where TExtraFile : ExtraFile, new()
    {
        private readonly IExtraFileRepository<TExtraFile> _repository;
        private readonly INewspaperService _newspaperService;
        private readonly IDiskProvider _diskProvider;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly Logger _logger;

        public ExtraFileService(IExtraFileRepository<TExtraFile> repository,
                                INewspaperService newspaperService,
                                IDiskProvider diskProvider,
                                IRecycleBinProvider recycleBinProvider,
                                Logger logger)
        {
            _repository = repository;
            _newspaperService = newspaperService;
            _diskProvider = diskProvider;
            _recycleBinProvider = recycleBinProvider;
            _logger = logger;
        }

        public List<TExtraFile> GetFilesByNewspaper(int newspaperId)
        {
            return _repository.GetFilesByNewspaper(newspaperId);
        }

        public List<TExtraFile> GetFilesByIssueFile(int issueFileId)
        {
            return _repository.GetFilesByIssueFile(issueFileId);
        }

        public TExtraFile FindByPath(int newspaperId, string path)
        {
            return _repository.FindByPath(newspaperId, path);
        }

        public void Upsert(TExtraFile extraFile)
        {
            Upsert(new List<TExtraFile> { extraFile });
        }

        public void Upsert(List<TExtraFile> extraFiles)
        {
            extraFiles.ForEach(m =>
            {
                m.LastUpdated = DateTime.UtcNow;

                if (m.Id == 0)
                {
                    m.Added = m.LastUpdated;
                }
            });

            _repository.InsertMany(extraFiles.Where(m => m.Id == 0).ToList());
            _repository.UpdateMany(extraFiles.Where(m => m.Id > 0).ToList());
        }

        public void Delete(int id)
        {
            _repository.Delete(id);
        }

        public void DeleteMany(IEnumerable<int> ids)
        {
            _repository.DeleteMany(ids);
        }

        public void HandleAsync(NewspaperDeletedEvent message)
        {
            _logger.Debug("Deleting Extra from database for newspaper: {0}", string.Join(',', message.Newspaper));
            _repository.DeleteForNewspaperIds(message.Newspaper.Select(m => m.Id).ToList());
        }

        public void Handle(IssueFileDeletedEvent message)
        {
            var issueFile = message.IssueFile;

            if (message.Reason == DeleteMediaFileReason.NoLinkedIssues)
            {
                _logger.Debug("Removing issue file from DB as part of cleanup routine, not deleting extra files from disk.");
            }
            else
            {
                var newspaper = _newspaperService.GetNewspaper(message.IssueFile.NewspaperId);

                foreach (var extra in _repository.GetFilesByIssueFile(issueFile.Id))
                {
                    var path = Path.Combine(newspaper.Path, extra.RelativePath);

                    if (_diskProvider.FileExists(path))
                    {
                        // Send to the recycling bin so they can be recovered if necessary
                        var subfolder = _diskProvider.GetParentFolder(newspaper.Path).GetRelativePath(_diskProvider.GetParentFolder(path));
                        _recycleBinProvider.DeleteFile(path, subfolder);
                    }
                }
            }

            _logger.Debug("Deleting Extra from database for issue file: {0}", issueFile);
            _repository.DeleteForIssueFile(issueFile.Id);
        }
    }
}
