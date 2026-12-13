using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.History
{
    public interface IHistoryRepository : IBasicRepository<IssueHistory>
    {
        IssueHistory MostRecentForIssue(int issueId);
        List<IssueHistory> FindByIssueId(int issueId);
        IssueHistory MostRecentForDownloadId(string downloadId);
        List<IssueHistory> FindByDownloadId(string downloadId);
        List<IssueHistory> GetByNewspaper(int newspaperId, IssueHistoryEventType? eventType);
        List<IssueHistory> GetBySeason(int newspaperId, int seasonNumber, IssueHistoryEventType? eventType);
        List<IssueHistory> GetByIssue(int issueId, IssueHistoryEventType? eventType);
        List<IssueHistory> FindDownloadHistory(int idNewspaperId, QualityModel quality);
        void DeleteForNewspaper(List<int> newspaperIds);
        List<IssueHistory> Since(DateTime date, IssueHistoryEventType? eventType);
        PagingSpec<IssueHistory> GetPaged(PagingSpec<IssueHistory> pagingSpec, int[] languages, int[] qualities);
    }

    public class HistoryRepository : BasicRepository<IssueHistory>, IHistoryRepository
    {
        public HistoryRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public IssueHistory MostRecentForIssue(int issueId)
        {
            return Query(h => h.IssueId == issueId).MaxBy(h => h.Date);
        }

        public List<IssueHistory> FindByIssueId(int issueId)
        {
            return Query(h => h.IssueId == issueId)
                        .OrderByDescending(h => h.Date)
                        .ToList();
        }

        public IssueHistory MostRecentForDownloadId(string downloadId)
        {
            return Query(h => h.DownloadId == downloadId).MaxBy(h => h.Date);
        }

        public List<IssueHistory> FindByDownloadId(string downloadId)
        {
            return Query(h => h.DownloadId == downloadId);
        }

        public List<IssueHistory> GetByNewspaper(int newspaperId, IssueHistoryEventType? eventType)
        {
            var builder = Builder().Join<IssueHistory, Newspaper>((h, a) => h.NewspaperId == a.Id)
                                   .Join<IssueHistory, Issue>((h, a) => h.IssueId == a.Id)
                                   .Where<IssueHistory>(h => h.NewspaperId == newspaperId);

            if (eventType.HasValue)
            {
                builder.Where<IssueHistory>(h => h.EventType == eventType);
            }

            return Query(builder).OrderByDescending(h => h.Date).ToList();
        }

        public List<IssueHistory> GetBySeason(int newspaperId, int seasonNumber, IssueHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<IssueHistory, Issue>((h, a) => h.IssueId == a.Id)
                .Join<IssueHistory, Newspaper>((h, a) => h.NewspaperId == a.Id)
                .Where<IssueHistory>(h => h.NewspaperId == newspaperId && h.Issue.SeasonNumber == seasonNumber);

            if (eventType.HasValue)
            {
                builder.Where<IssueHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<IssueHistory, Issue>(
                builder,
                (history, issue) =>
                {
                    history.Issue = issue;
                    return history;
                }).OrderByDescending(h => h.Date).ToList();
        }

        public List<IssueHistory> GetByIssue(int issueId, IssueHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<IssueHistory, Newspaper>((h, a) => h.NewspaperId == a.Id)
                .Join<IssueHistory, Issue>((h, a) => h.IssueId == a.Id)
                .Where<IssueHistory>(h => h.IssueId == issueId);

            if (eventType.HasValue)
            {
                builder.Where<IssueHistory>(h => h.EventType == eventType);
            }

            return Query(builder).OrderByDescending(h => h.Date).ToList();
        }

        public List<IssueHistory> FindDownloadHistory(int idNewspaperId, QualityModel quality)
        {
            return Query(h =>
                 h.NewspaperId == idNewspaperId &&
                 h.Quality == quality &&
                 (h.EventType == IssueHistoryEventType.Grabbed ||
                 h.EventType == IssueHistoryEventType.DownloadFailed ||
                 h.EventType == IssueHistoryEventType.DownloadFolderImported))
                 .ToList();
        }

        public void DeleteForNewspaper(List<int> newspaperIds)
        {
            Delete(c => newspaperIds.Contains(c.NewspaperId));
        }

        public List<IssueHistory> Since(DateTime date, IssueHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<IssueHistory, Newspaper>((h, a) => h.NewspaperId == a.Id)
                .Join<IssueHistory, Issue>((h, a) => h.IssueId == a.Id)
                .Where<IssueHistory>(x => x.Date >= date);

            if (eventType.HasValue)
            {
                builder.Where<IssueHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<IssueHistory, Newspaper, Issue>(builder, (history, newspaper, issue) =>
            {
                history.Newspaper = newspaper;
                history.Issue = issue;
                return history;
            }).OrderBy(h => h.Date).ToList();
        }

        public PagingSpec<IssueHistory> GetPaged(PagingSpec<IssueHistory> pagingSpec, int[] languages, int[] qualities)
        {
            var sortingByQuality = string.Equals(pagingSpec.SortKey, "quality", StringComparison.OrdinalIgnoreCase);
            var customSortExpression = sortingByQuality ? "COALESCE(\"r\".\"Score\", -1)" : null;

            pagingSpec.Records = GetPagedRecords(PagedBuilder(languages, qualities, sortingByQuality), pagingSpec, PagedQuery, customSortExpression);

            var countTemplate = $"SELECT COUNT(*) FROM (SELECT /**select**/ FROM \"{TableMapping.Mapper.TableNameMapping(typeof(IssueHistory))}\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/) AS \"Inner\"";
            pagingSpec.TotalRecords = GetPagedRecordCount(PagedBuilder(languages, qualities, sortingByQuality).Select(typeof(IssueHistory)), pagingSpec, countTemplate);

            return pagingSpec;
        }

        private SqlBuilder PagedBuilder(int[] languages, int[] qualities, bool joinQualityRanks)
        {
            var builder = Builder()
                .Join<IssueHistory, Newspaper>((h, a) => h.NewspaperId == a.Id)
                .Join<IssueHistory, Issue>((h, a) => h.IssueId == a.Id);

            if (joinQualityRanks)
            {
                var qualityIdExpr = _database.DatabaseType == DatabaseType.PostgreSQL
                    ? "(\"History\".\"Quality\"::jsonb ->> 'quality')::int"
                    : "json_extract(\"History\".\"Quality\", '$.quality')";

                builder.LeftJoin(
                    $"\"QualityProfileQualityRanks\" AS \"r\" " +
                    $"ON \"r\".\"ProfileId\" = \"Newspaper\".\"QualityProfileId\" " +
                    $"AND \"r\".\"QualityId\" = {qualityIdExpr}");
            }

            if (languages is { Length: > 0 })
            {
                builder.Where($"({BuildLanguageWhereClause(languages)})");
            }

            if (qualities is { Length: > 0 })
            {
                builder.Where($"({BuildQualityWhereClause(qualities)})");
            }

            return builder;
        }

        protected override IEnumerable<IssueHistory> PagedQuery(SqlBuilder builder) =>
            _database.QueryJoined<IssueHistory, Newspaper, Issue>(builder, (history, newspaper, issue) =>
            {
                history.Newspaper = newspaper;
                history.Issue = issue;
                return history;
            });

        private string BuildLanguageWhereClause(int[] languages)
        {
            var clauses = new List<string>();

            foreach (var language in languages)
            {
                // There are 4 different types of values we should see:
                // - Not the last value in the array
                // - When it's the last value in the array and on different OSes
                // - When it was converted from a single language

                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(IssueHistory))}\".\"Languages\" LIKE '[% {language},%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(IssueHistory))}\".\"Languages\" LIKE '[% {language}' || CHAR(13) || '%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(IssueHistory))}\".\"Languages\" LIKE '[% {language}' || CHAR(10) || '%]'");
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(IssueHistory))}\".\"Languages\" LIKE '[{language}]'");
            }

            return $"({string.Join(" OR ", clauses)})";
        }

        private string BuildQualityWhereClause(int[] qualities)
        {
            var clauses = new List<string>();

            foreach (var quality in qualities)
            {
                clauses.Add($"\"{TableMapping.Mapper.TableNameMapping(typeof(IssueHistory))}\".\"Quality\" LIKE '%_quality_: {quality},%'");
            }

            return $"({string.Join(" OR ", clauses)})";
        }
    }
}
