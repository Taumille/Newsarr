using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileService
    {
        IssueFile Add(IssueFile issueFile);
        void Update(IssueFile issueFile);
        void Update(List<IssueFile> issueFiles);
        void Delete(IssueFile issueFile, DeleteMediaFileReason reason);
        List<IssueFile> GetFilesByNewspaper(int newspaperId);
        List<IssueFile> GetFilesByNewspaperIds(List<int> newspaperIds);
        List<IssueFile> GetFilesBySeason(int newspaperId, int seasonNumber);
        List<IssueFile> GetFiles(IEnumerable<int> ids);
        List<IssueFile> GetFilesWithoutMediaInfo();
        List<string> FilterExistingFiles(List<string> files, Newspaper newspaper);
        IssueFile Get(int id);
        List<IssueFile> Get(IEnumerable<int> ids);
        List<IssueFile> GetFilesWithRelativePath(int newspaperId, string relativePath);
    }

    public class MediaFileService : IMediaFileService, IHandleAsync<NewspaperDeletedEvent>
    {
        private readonly IEventAggregator _eventAggregator;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly Logger _logger;

        public MediaFileService(IMediaFileRepository mediaFileRepository, IEventAggregator eventAggregator, Logger logger)
        {
            _mediaFileRepository = mediaFileRepository;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public IssueFile Add(IssueFile issueFile)
        {
            var addedFile = _mediaFileRepository.Insert(issueFile);
            _eventAggregator.PublishEvent(new IssueFileAddedEvent(addedFile));
            return addedFile;
        }

        public void Update(IssueFile issueFile)
        {
            _mediaFileRepository.Update(issueFile);
        }

        public void Update(List<IssueFile> issueFiles)
        {
            _mediaFileRepository.UpdateMany(issueFiles);
        }

        public void Delete(IssueFile issueFile, DeleteMediaFileReason reason)
        {
            // Little hack so we have the issues and newspaper attached for the event consumers
            issueFile.Issues.LazyLoad();
            issueFile.Path = Path.Combine(issueFile.Newspaper.Value.Path, issueFile.RelativePath);

            _mediaFileRepository.Delete(issueFile);
            _eventAggregator.PublishEvent(new IssueFileDeletedEvent(issueFile, reason));
        }

        public List<IssueFile> GetFilesByNewspaper(int newspaperId)
        {
            return _mediaFileRepository.GetFilesByNewspaper(newspaperId);
        }

        public List<IssueFile> GetFilesByNewspaperIds(List<int> newspaperIds)
        {
            return _mediaFileRepository.GetFilesByNewspaperIds(newspaperIds);
        }

        public List<IssueFile> GetFilesBySeason(int newspaperId, int seasonNumber)
        {
            return _mediaFileRepository.GetFilesBySeason(newspaperId, seasonNumber);
        }

        public List<IssueFile> GetFiles(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public List<IssueFile> GetFilesWithoutMediaInfo()
        {
            return _mediaFileRepository.GetFilesWithoutMediaInfo();
        }

        public List<string> FilterExistingFiles(List<string> files, Newspaper newspaper)
        {
            var newspaperFiles = GetFilesByNewspaper(newspaper.Id);

            return FilterExistingFiles(files, newspaperFiles, newspaper);
        }

        public IssueFile Get(int id)
        {
            return _mediaFileRepository.Get(id);
        }

        public List<IssueFile> Get(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public List<IssueFile> GetFilesWithRelativePath(int newspaperId, string relativePath)
        {
            return _mediaFileRepository.GetFilesWithRelativePath(newspaperId, relativePath);
        }

        public void HandleAsync(NewspaperDeletedEvent message)
        {
            _mediaFileRepository.DeleteForNewspaper(message.Newspaper.Select(s => s.Id).ToList());
        }

        public static List<string> FilterExistingFiles(List<string> files, List<IssueFile> newspaperFiles, Newspaper newspaper)
        {
            var newspaperFilePaths = newspaperFiles.Select(f => Path.Combine(newspaper.Path, f.RelativePath)).ToList();

            if (!newspaperFilePaths.Any())
            {
                return files;
            }

            return files.Except(newspaperFilePaths, PathEqualityComparer.Instance).ToList();
        }
    }
}
