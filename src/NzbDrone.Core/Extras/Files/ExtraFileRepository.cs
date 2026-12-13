using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Extras.Files
{
    public interface IExtraFileRepository<TExtraFile> : IBasicRepository<TExtraFile>
        where TExtraFile : ExtraFile, new()
    {
        void DeleteForNewspaperIds(List<int> newspaperIds);
        void DeleteForSeason(int newspaperId, int seasonNumber);
        void DeleteForIssueFile(int issueFileId);
        List<TExtraFile> GetFilesByNewspaper(int newspaperId);
        List<TExtraFile> GetFilesBySeason(int newspaperId, int seasonNumber);
        List<TExtraFile> GetFilesByIssueFile(int issueFileId);
        TExtraFile FindByPath(int newspaperId, string path);
    }

    public class ExtraFileRepository<TExtraFile> : BasicRepository<TExtraFile>, IExtraFileRepository<TExtraFile>
        where TExtraFile : ExtraFile, new()
    {
        public ExtraFileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public void DeleteForNewspaperIds(List<int> newspaperIds)
        {
            Delete(c => newspaperIds.Contains(c.NewspaperId));
        }

        public void DeleteForSeason(int newspaperId, int seasonNumber)
        {
            Delete(c => c.NewspaperId == newspaperId && c.SeasonNumber == seasonNumber);
        }

        public void DeleteForIssueFile(int issueFileId)
        {
            Delete(c => c.IssueFileId == issueFileId);
        }

        public List<TExtraFile> GetFilesByNewspaper(int newspaperId)
        {
            return Query(c => c.NewspaperId == newspaperId);
        }

        public List<TExtraFile> GetFilesBySeason(int newspaperId, int seasonNumber)
        {
            return Query(c => c.NewspaperId == newspaperId && c.SeasonNumber == seasonNumber);
        }

        public List<TExtraFile> GetFilesByIssueFile(int issueFileId)
        {
            return Query(c => c.IssueFileId == issueFileId);
        }

        public TExtraFile FindByPath(int newspaperId, string path)
        {
            return Query(c => c.NewspaperId == newspaperId && c.RelativePath == path).SingleOrDefault();
        }
    }
}
