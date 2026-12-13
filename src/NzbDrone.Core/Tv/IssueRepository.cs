using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using NLog;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Tv
{
    public interface IIssueRepository : IBasicRepository<Issue>
    {
        Issue Find(int newspaperId, int season, int issueNumber);
        Issue Find(int newspaperId, int absoluteIssueNumber);
        List<Issue> Find(int newspaperId, string date);
        List<Issue> GetIssues(int newspaperId);
        List<Issue> GetIssues(int newspaperId, int seasonNumber);
        List<Issue> GetIssuesByNewspaperIds(List<int> newspaperIds);
        List<Issue> GetIssuesBySceneSeason(int newspaperId, int sceneSeasonNumber);
        List<Issue> GetIssueByFileId(int fileId);
        List<Issue> IssuesWithFiles(int newspaperId);
        PagingSpec<Issue> IssuesWithoutFiles(PagingSpec<Issue> pagingSpec, bool includeSpecials, HashSet<int> newspaperTags = null);
        PagingSpec<Issue> IssuesWhereCutoffUnmet(PagingSpec<Issue> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> newspaperTags = null, List<int> quality = null);
        List<Issue> FindIssuesBySceneNumbering(int newspaperId, int seasonNumber, int issueNumber);
        List<Issue> FindIssuesBySceneNumbering(int newspaperId, int sceneAbsoluteIssueNumber);
        List<Issue> IssuesBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored, bool includeSpecials);
        void SetMonitoredFlat(Issue issue, bool monitored);
        void SetMonitoredBySeason(int newspaperId, int seasonNumber, bool monitored);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        List<int> SetMonitored(int newspaperId, MonitorTypes monitor, int firstSeason, int lastSeason);
        void SetFileId(Issue issue, int fileId);
        void ClearFileId(Issue issue, bool unmonitor);
    }

    public class IssueRepository : BasicRepository<Issue>, IIssueRepository
    {
        private readonly Logger _logger;

        public IssueRepository(IMainDatabase database, IEventAggregator eventAggregator, Logger logger)
            : base(database, eventAggregator)
        {
            _logger = logger;
        }

        protected override IEnumerable<Issue> PagedQuery(SqlBuilder builder) =>
            _database.QueryJoined<Issue, Newspaper>(builder, (issue, newspaper) =>
            {
                issue.Newspaper = newspaper;
                return issue;
            });

        public Issue Find(int newspaperId, int season, int issueNumber)
        {
            return Query(s => s.NewspaperId == newspaperId && s.SeasonNumber == season && s.IssueNumber == issueNumber)
                               .SingleOrDefault();
        }

        public Issue Find(int newspaperId, int absoluteIssueNumber)
        {
            return Query(s => s.NewspaperId == newspaperId && s.AbsoluteIssueNumber == absoluteIssueNumber)
                        .SingleOrDefault();
        }

        public List<Issue> Find(int newspaperId, string date)
        {
            return Query(s => s.NewspaperId == newspaperId && s.AirDate == date).ToList();
        }

        public List<Issue> GetIssues(int newspaperId)
        {
            return Query(s => s.NewspaperId == newspaperId).ToList();
        }

        public List<Issue> GetIssues(int newspaperId, int seasonNumber)
        {
            return Query(s => s.NewspaperId == newspaperId && s.SeasonNumber == seasonNumber).ToList();
        }

        public List<Issue> GetIssuesByNewspaperIds(List<int> newspaperIds)
        {
            return Query(s => newspaperIds.Contains(s.NewspaperId)).ToList();
        }

        public List<Issue> GetIssuesBySceneSeason(int newspaperId, int seasonNumber)
        {
            return Query(s => s.NewspaperId == newspaperId && s.SceneSeasonNumber == seasonNumber).ToList();
        }

        public List<Issue> GetIssueByFileId(int fileId)
        {
            return Query(e => e.IssueFileId == fileId).ToList();
        }

        public List<Issue> IssuesWithFiles(int newspaperId)
        {
            var builder = Builder()
                .Join<Issue, IssueFile>((e, ef) => e.IssueFileId == ef.Id)
                .Where<Issue>(e => e.NewspaperId == newspaperId);

            return _database.QueryJoined<Issue, IssueFile>(
                builder,
                (issue, issueFile) =>
                {
                    issue.IssueFile = issueFile;
                    return issue;
                }).ToList();
        }

        public PagingSpec<Issue> IssuesWithoutFiles(PagingSpec<Issue> pagingSpec, bool includeSpecials, HashSet<int> newspaperTags = null)
        {
            var currentTime = DateTime.UtcNow;
            var startingSeasonNumber = 1;

            if (includeSpecials)
            {
                startingSeasonNumber = 0;
            }

            pagingSpec.Records = GetPagedRecords(IssuesWithoutFilesBuilder(currentTime, startingSeasonNumber, newspaperTags), pagingSpec, PagedQuery);
            pagingSpec.TotalRecords = GetPagedRecordCount(IssuesWithoutFilesBuilder(currentTime, startingSeasonNumber, newspaperTags).SelectCountDistinct<Issue>(x => x.Id), pagingSpec);

            return pagingSpec;
        }

        public PagingSpec<Issue> IssuesWhereCutoffUnmet(PagingSpec<Issue> pagingSpec, List<QualitiesBelowCutoff> qualitiesBelowCutoff, bool includeSpecials, HashSet<int> newspaperTags = null, List<int> quality = null)
        {
            var startingSeasonNumber = includeSpecials ? 0 : 1;
            var sortingByQuality = string.Equals(pagingSpec.SortKey, "quality", StringComparison.OrdinalIgnoreCase);
            var customSortExpression = sortingByQuality ? "MAX(COALESCE(\"r\".\"Score\", -1))" : null;

            pagingSpec.Records = GetPagedRecords(IssuesWhereCutoffUnmetBuilder(qualitiesBelowCutoff, startingSeasonNumber, newspaperTags, quality, sortingByQuality), pagingSpec, PagedQuery, customSortExpression);

            var countTemplate = $"SELECT COUNT(*) FROM (SELECT /**select**/ FROM \"{TableMapping.Mapper.TableNameMapping(typeof(Issue))}\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/) AS \"Inner\"";
            pagingSpec.TotalRecords = GetPagedRecordCount(IssuesWhereCutoffUnmetBuilder(qualitiesBelowCutoff, startingSeasonNumber, newspaperTags, quality, sortingByQuality).Select(typeof(Issue)), pagingSpec, countTemplate);

            return pagingSpec;
        }

        public List<Issue> FindIssuesBySceneNumbering(int newspaperId, int seasonNumber, int issueNumber)
        {
            return Query(s => s.NewspaperId == newspaperId && s.SceneSeasonNumber == seasonNumber && s.SceneIssueNumber == issueNumber).ToList();
        }

        public List<Issue> FindIssuesBySceneNumbering(int newspaperId, int sceneAbsoluteIssueNumber)
        {
            return Query(s => s.NewspaperId == newspaperId && s.SceneAbsoluteIssueNumber == sceneAbsoluteIssueNumber).ToList();
        }

        public List<Issue> IssuesBetweenDates(DateTime startDate, DateTime endDate, bool includeUnmonitored, bool includeSpecials)
        {
            var builder = Builder().Where<Issue>(rg => rg.AirDateUtc >= startDate && rg.AirDateUtc <= endDate)
                .Join<Issue, Newspaper>((l, r) => l.NewspaperId == r.Id);

            if (!includeSpecials)
            {
                builder = builder.Where<Issue>(e => e.SeasonNumber != 0);
            }

            if (!includeUnmonitored)
            {
                builder = builder.Where<Issue>(e => e.Monitored == true)
                    .Where<Newspaper>(e => e.Monitored == true);
            }

            return Query(builder);
        }

        public void SetMonitoredFlat(Issue issue, bool monitored)
        {
            issue.Monitored = monitored;
            SetFields(issue, p => p.Monitored);

            ModelUpdated(issue, true);
        }

        public void SetMonitoredBySeason(int newspaperId, int seasonNumber, bool monitored)
        {
            using (var conn = _database.OpenConnection())
            {
                conn.Execute("UPDATE \"Issues\" SET \"Monitored\" = @monitored WHERE \"NewspaperId\" = @newspaperId AND \"SeasonNumber\" = @seasonNumber AND \"Monitored\" != @monitored",
                    new { newspaperId = newspaperId, seasonNumber = seasonNumber, monitored = monitored });
            }
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            var issues = ids.Select(x => new Issue { Id = x, Monitored = monitored }).ToList();
            SetFields(issues, p => p.Monitored);
        }

        public List<int> SetMonitored(int newspaperId, MonitorTypes monitor, int firstSeason, int lastSeason)
        {
            var parameters = new DynamicParameters();
            parameters.Add("newspaperId", newspaperId);

            using var conn = _database.OpenConnection();

            if (monitor is MonitorTypes.MonitorSpecials or MonitorTypes.UnmonitorSpecials)
            {
                SetMonitoredWhere(conn, null, "\"NewspaperId\" = @newspaperId AND \"SeasonNumber\" = 0", monitor == MonitorTypes.MonitorSpecials, parameters);

                return GetSeasonNumbersWithMonitoredIssues(conn, newspaperId);
            }

            if (monitor == MonitorTypes.None)
            {
                SetMonitoredWhere(conn, null, "\"NewspaperId\" = @newspaperId", false, parameters);

                return new List<int>();
            }

            string predicate;

            if (monitor == MonitorTypes.All)
            {
                predicate = "\"SeasonNumber\" > 0";
            }
            else if (monitor == MonitorTypes.Future)
            {
                predicate = "\"SeasonNumber\" > 0 AND (\"AirDateUtc\" IS NULL OR \"AirDateUtc\" >= @now)";
                parameters.Add("now", DateTime.UtcNow);
            }
            else if (monitor == MonitorTypes.Missing)
            {
                predicate = "\"SeasonNumber\" > 0 AND \"IssueFileId\" = 0";
            }
            else if (monitor == MonitorTypes.Existing)
            {
                predicate = "\"SeasonNumber\" > 0 AND \"IssueFileId\" <> 0";
            }
            else if (monitor == MonitorTypes.Pilot)
            {
                predicate = "\"SeasonNumber\" > 0 AND \"SeasonNumber\" = @firstSeason AND \"IssueNumber\" = 1";
                parameters.Add("firstSeason", firstSeason);
            }
            else if (monitor == MonitorTypes.FirstSeason)
            {
                predicate = "\"SeasonNumber\" > 0 AND \"SeasonNumber\" = @firstSeason";
                parameters.Add("firstSeason", firstSeason);
            }
#pragma warning disable CS0612
            else if (monitor is MonitorTypes.LastSeason or MonitorTypes.LatestSeason)
#pragma warning restore CS0612
            {
                predicate = "\"SeasonNumber\" > 0 AND \"SeasonNumber\" = @lastSeason";
                parameters.Add("lastSeason", lastSeason);
            }
            else if (monitor == MonitorTypes.Recent)
            {
                predicate = "\"SeasonNumber\" > 0 AND (\"AirDateUtc\" IS NULL OR \"AirDateUtc\" >= @cutoff)";
                parameters.Add("cutoff", DateTime.UtcNow.AddDays(-90));
            }
            else
            {
                return GetSeasonNumbersWithMonitoredIssues(conn, newspaperId);
            }

            using (var tran = conn.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                SetMonitoredWhere(conn, tran, $"\"NewspaperId\" = @newspaperId AND ({predicate})", true, parameters);
                SetMonitoredWhere(conn, tran, $"\"NewspaperId\" = @newspaperId AND NOT ({predicate})", false, parameters);
                tran.Commit();
            }

            return GetSeasonNumbersWithMonitoredIssues(conn, newspaperId);
        }

        public void SetFileId(Issue issue, int fileId)
        {
            issue.IssueFileId = fileId;

            SetFields(issue, ep => ep.IssueFileId);

            ModelUpdated(issue, true);
        }

        public void ClearFileId(Issue issue, bool unmonitor)
        {
            issue.IssueFileId = 0;
            issue.Monitored &= !unmonitor;

            SetFields(issue, ep => ep.IssueFileId, ep => ep.Monitored);

            ModelUpdated(issue, true);
        }

        private SqlBuilder IssuesWithoutFilesBuilder(DateTime currentTime, int startingSeasonNumber, HashSet<int> newspaperTags)
        {
            var builder = Builder()
                .Join<Issue, Newspaper>((l, r) => l.NewspaperId == r.Id)
                .Where<Issue>(f => f.IssueFileId == 0)
                .Where<Issue>(f => f.SeasonNumber >= startingSeasonNumber)
                .Where(BuildAirDateUtcCutoffWhereClause(currentTime));

            if (newspaperTags is { Count: > 0 })
            {
                builder = builder.Where(BuildNewspaperTagsWhereClause(newspaperTags));
            }

            return builder;
        }

        private string BuildAirDateUtcCutoffWhereClause(DateTime currentTime)
        {
            if (_database.DatabaseType == DatabaseType.PostgreSQL)
            {
                return string.Format("\"Issues\".\"AirDateUtc\" + make_interval(mins => \"Newspaper\".\"Runtime\") <= '{0}'",
                                     currentTime.ToString("yyyy-MM-dd HH:mm:ss"));
            }

            return string.Format("datetime(strftime('%s', \"Issues\".\"AirDateUtc\") + \"Newspaper\".\"Runtime\" * 60,  'unixepoch') <= '{0}'",
                                 currentTime.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        private SqlBuilder IssuesWhereCutoffUnmetBuilder(List<QualitiesBelowCutoff> qualitiesBelowCutoff, int startingSeasonNumber, HashSet<int> newspaperTags, List<int> qualities, bool joinQualityRanks)
        {
            var builder = Builder()
                .Join<Issue, Newspaper>((e, s) => e.NewspaperId == s.Id)
                .LeftJoin<Issue, IssueFile>((e, ef) => e.IssueFileId == ef.Id)
                .Where<Issue>(e => e.IssueFileId != 0)
                .Where<Issue>(e => e.SeasonNumber >= startingSeasonNumber)
                .Where(
                    string.Format("({0})",
                        BuildQualityCutoffWhereClause(qualitiesBelowCutoff)));

            if (newspaperTags is { Count: > 0 })
            {
                builder = builder.Where(BuildNewspaperTagsWhereClause(newspaperTags));
            }

            if (qualities is { Count: > 0 })
            {
                builder = builder.Where(BuildQualityFilterWhereClause(qualities));
            }

            builder = builder
                .GroupBy<Issue>(e => e.Id)
                .GroupBy<Newspaper>(s => s.Id);

            if (joinQualityRanks)
            {
                var qualityIdExpr = _database.DatabaseType == DatabaseType.PostgreSQL
                    ? "(\"IssueFiles\".\"Quality\"::jsonb ->> 'quality')::int"
                    : "json_extract(\"IssueFiles\".\"Quality\", '$.quality')";

                builder.LeftJoin(
                    $"\"QualityProfileQualityRanks\" AS \"r\" " +
                    $"ON \"r\".\"ProfileId\" = \"Newspaper\".\"QualityProfileId\" " +
                    $"AND \"r\".\"QualityId\" = {qualityIdExpr}");
            }

            return builder;
        }

        private string BuildQualityCutoffWhereClause(List<QualitiesBelowCutoff> qualitiesBelowCutoff)
        {
            var clauses = new List<string>();

            foreach (var profile in qualitiesBelowCutoff)
            {
                foreach (var belowCutoff in profile.QualityIds)
                {
                    clauses.Add(string.Format("(\"Newspaper\".\"QualityProfileId\" = {0} AND \"IssueFiles\".\"Quality\" LIKE '%_quality_: {1},%')", profile.ProfileId, belowCutoff));
                }
            }

            return string.Format("({0})", string.Join(" OR ", clauses));
        }

        private string BuildNewspaperTagsWhereClause(HashSet<int> tagIds)
        {
            var ids = string.Join(",", tagIds);

            if (_database.DatabaseType == DatabaseType.PostgreSQL)
            {
                return string.Format(
                    "EXISTS (SELECT 1 FROM jsonb_array_elements_text(\"Newspaper\".\"Tags\"::jsonb) AS elem WHERE elem::int IN ({0}))",
                    ids);
            }

            return string.Format(
                "EXISTS (SELECT 1 FROM json_each(\"Newspaper\".\"Tags\") WHERE json_each.value IN ({0}))",
                ids);
        }

        private string BuildQualityFilterWhereClause(List<int> qualityIds)
        {
            var clauses = qualityIds
                .Select(id => string.Format("\"IssueFiles\".\"Quality\" LIKE '%_quality_: {0},%'", id))
                .ToList();

            return string.Format("({0})", string.Join(" OR ", clauses));
        }

        private List<int> GetSeasonNumbersWithMonitoredIssues(IDbConnection conn, int newspaperId)
        {
            return conn.Query<int>("SELECT DISTINCT \"SeasonNumber\" FROM \"Issues\" WHERE \"NewspaperId\" = @newspaperId AND \"Monitored\" = @monitored",
                new { newspaperId, monitored = true }).ToList();
        }

        private void SetMonitoredWhere(IDbConnection conn, IDbTransaction tran, string whereClause, bool monitored, DynamicParameters parameters)
        {
            var p = new DynamicParameters(parameters);
            p.Add("monitored", monitored);

            conn.Execute($"UPDATE \"Issues\" SET \"Monitored\" = @monitored WHERE {whereClause} AND \"Monitored\" <> @monitored", p, tran);
        }

        private Issue FindOneByAirDate(int newspaperId, string date)
        {
            var issues = Query(s => s.NewspaperId == newspaperId && s.AirDate == date).ToList();

            if (!issues.Any())
            {
                return null;
            }

            if (issues.Count == 1)
            {
                return issues.First();
            }

            _logger.Debug("Multiple issues with the same air date were found, will exclude specials");

            var regularIssues = issues.Where(e => e.SeasonNumber > 0).ToList();

            if (regularIssues.Count == 1)
            {
                _logger.Debug("Left with one issue after excluding specials");
                return regularIssues.First();
            }

            throw new InvalidOperationException("Multiple issues with the same air date found");
        }
    }
}
