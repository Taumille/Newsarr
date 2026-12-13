using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileRepository : IBasicRepository<IssueFile>
    {
        List<IssueFile> GetFilesByNewspaper(int newspaperId);
        List<IssueFile> GetFilesByNewspaperIds(List<int> newspaperIds);
        List<IssueFile> GetFilesBySeason(int newspaperId, int seasonNumber);
        List<IssueFile> GetFilesWithoutMediaInfo();
        List<IssueFile> GetFilesWithRelativePath(int newspaperId, string relativePath);
        void DeleteForNewspaper(List<int> newspaperIds);
    }

    public class MediaFileRepository : BasicRepository<IssueFile>, IMediaFileRepository
    {
        public MediaFileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<IssueFile> GetFilesByNewspaper(int newspaperId)
        {
            return Query(c => c.NewspaperId == newspaperId).ToList();
        }

        public List<IssueFile> GetFilesByNewspaperIds(List<int> newspaperIds)
        {
            return Query(c => newspaperIds.Contains(c.NewspaperId)).ToList();
        }

        public List<IssueFile> GetFilesBySeason(int newspaperId, int seasonNumber)
        {
            return Query(c => c.NewspaperId == newspaperId && c.SeasonNumber == seasonNumber).ToList();
        }

        public List<IssueFile> GetFilesWithoutMediaInfo()
        {
            return Query(c => c.MediaInfo == null).ToList();
        }

        public List<IssueFile> GetFilesWithRelativePath(int newspaperId, string relativePath)
        {
            return Query(c => c.NewspaperId == newspaperId && c.RelativePath == relativePath)
                        .ToList();
        }

        public void DeleteForNewspaper(List<int> newspaperIds)
        {
            Delete(x => newspaperIds.Contains(x.NewspaperId));
        }
    }
}
