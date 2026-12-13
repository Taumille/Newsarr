using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Tv
{
    public interface INewspaperRepository : IBasicRepository<Newspaper>
    {
        bool NewspaperPathExists(string path);
        List<Newspaper> FindAllByTitle(string cleanTitle);
        List<Newspaper> FindAllByTitle(string cleanTitle, int year);
        List<Newspaper> FindByTitleInexact(string cleanTitle);
        Newspaper FindByTvdbId(int tvdbId);
        List<Newspaper> FindByTvRageId(int tvRageId);
        List<Newspaper> FindByImdbId(string imdbId);
        List<Newspaper> FindByTmdbId(int tmdbId);
        Newspaper FindByPath(string path);
        List<Newspaper> FindByIds(List<int> ids);
        List<Newspaper> FindByStatus(NewspaperStatusType status);
        Dictionary<int, int> AllNewspaperTvdbIds();
        Dictionary<int, string> AllNewspaperPaths();
        Dictionary<int, List<int>> AllNewspaperTags();
        Dictionary<int, int> AllNewspaperQualityProfiles();
    }

    public class NewspaperRepository : BasicRepository<Newspaper>, INewspaperRepository
    {
        public NewspaperRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public bool NewspaperPathExists(string path)
        {
            return Query(c => c.Path == path).Any();
        }

        public List<Newspaper> FindAllByTitle(string cleanTitle)
        {
            cleanTitle = cleanTitle.ToLowerInvariant();

            var newspaper = Query(s => s.CleanOriginalTitle == cleanTitle || s.CleanTitle == cleanTitle)
                                        .ToList();

            return PreferCleanTitleMatches(newspaper, cleanTitle);
        }

        public List<Newspaper> FindAllByTitle(string cleanTitle, int year)
        {
            cleanTitle = cleanTitle.ToLowerInvariant();

            var newspaper = Query(s => (s.CleanOriginalTitle == cleanTitle || s.CleanTitle == cleanTitle) && s.Year == year).ToList();

            return PreferCleanTitleMatches(newspaper, cleanTitle);
        }

        public List<Newspaper> FindByTitleInexact(string cleanTitle)
        {
            var builder = Builder().Where($"(instr(@cleanTitle, \"Newspaper\".\"CleanOriginalTitle\") OR instr(@cleanTitle, \"Newspaper\".\"CleanTitle\"))", new { cleanTitle = cleanTitle });

            if (_database.DatabaseType == DatabaseType.PostgreSQL)
            {
                builder = Builder().Where($"((strpos(@cleanTitle, \"Newspaper\".\"CleanOriginalTitle\") > 0) OR (strpos(@cleanTitle, \"Newspaper\".\"CleanTitle\") > 0))", new { cleanTitle = cleanTitle });
            }

            return Query(builder).ToList();
        }

        public Newspaper FindByTvdbId(int tvdbId)
        {
            return Query(s => s.TvdbId == tvdbId).SingleOrDefault();
        }

        public List<Newspaper> FindByTvRageId(int tvRageId)
        {
            return Query(s => s.TvRageId == tvRageId).ToList();
        }

        public List<Newspaper> FindByImdbId(string imdbId)
        {
            return Query(s => s.ImdbId == imdbId).ToList();
        }

        public List<Newspaper> FindByTmdbId(int tmdbId)
        {
            return Query(s => s.TmdbId == tmdbId).ToList();
        }

        public Newspaper FindByPath(string path)
        {
            return Query(s => s.Path == path)
                        .FirstOrDefault();
        }

        public List<Newspaper> FindByIds(List<int> ids)
        {
            return Query(s => ids.Contains(s.Id));
        }

        public List<Newspaper> FindByStatus(NewspaperStatusType status)
        {
            return Query(s => s.Status == status);
        }

        public Dictionary<int, int> AllNewspaperTvdbIds()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"TvdbId\" AS Value FROM \"Newspaper\"";
                return conn.Query<KeyValuePair<int, int>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Dictionary<int, string> AllNewspaperPaths()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"Path\" AS Value FROM \"Newspaper\"";
                return conn.Query<KeyValuePair<int, string>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Dictionary<int, List<int>> AllNewspaperTags()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"Tags\" AS Value FROM \"Newspaper\" WHERE \"Tags\" IS NOT NULL";
                return conn.Query<KeyValuePair<int, List<int>>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Dictionary<int, int> AllNewspaperQualityProfiles()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS Key, \"QualityProfileId\" AS Value FROM \"Newspaper\"";
                return conn.Query<KeyValuePair<int, int>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        private List<Newspaper> PreferCleanTitleMatches(List<Newspaper> newspaper, string cleanTitle)
        {
            if (newspaper.Count <= 1)
            {
                return newspaper;
            }

            var exactMatches = newspaper.Where(s => s.CleanTitle == cleanTitle).ToList();

            return exactMatches.Count > 0 ? exactMatches : newspaper;
        }
    }
}
