using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.NewspaperStats
{
    public interface INewspaperStatisticsRepository
    {
        List<SeasonStatistics> NewspaperStatistics();
        List<SeasonStatistics> NewspaperStatistics(int newspaperId);
    }

    public class NewspaperStatisticsRepository : INewspaperStatisticsRepository
    {
        private const string _selectIssuesTemplate = "SELECT /**select**/ FROM \"Issues\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
        private const string _selectIssueFilesTemplate = "SELECT /**select**/ FROM \"IssueFiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";

        private readonly IMainDatabase _database;

        public NewspaperStatisticsRepository(IMainDatabase database)
        {
            _database = database;
        }

        public List<SeasonStatistics> NewspaperStatistics()
        {
            var time = DateTime.UtcNow;
            return MapResults(Query(IssuesBuilder(time), _selectIssuesTemplate),
                Query(IssueFilesBuilder(), _selectIssueFilesTemplate));
        }

        public List<SeasonStatistics> NewspaperStatistics(int newspaperId)
        {
            var time = DateTime.UtcNow;

            return MapResults(Query(IssuesBuilder(time).Where<Issue>(x => x.NewspaperId == newspaperId), _selectIssuesTemplate),
                Query(IssueFilesBuilder().Where<IssueFile>(x => x.NewspaperId == newspaperId), _selectIssueFilesTemplate));
        }

        private List<SeasonStatistics> MapResults(List<SeasonStatistics> issuesResult, List<SeasonStatistics> filesResult)
        {
            issuesResult.ForEach(e =>
            {
                var file = filesResult.SingleOrDefault(f => f.NewspaperId == e.NewspaperId && f.SeasonNumber == e.SeasonNumber);

                e.SizeOnDisk = file?.SizeOnDisk ?? 0;
                e.ReleaseGroupsString = file?.ReleaseGroupsString;
                e.ReleaseTypesString = file?.ReleaseTypesString;
                e.IssueFileQualitiesString = file?.IssueFileQualitiesString;
            });

            return issuesResult;
        }

        private List<SeasonStatistics> Query(SqlBuilder builder, string template)
        {
            var sql = builder.AddTemplate(template).LogQuery();

            using (var conn = _database.OpenConnection())
            {
                return conn.Query<SeasonStatistics>(sql.RawSql, sql.Parameters).ToList();
            }
        }

        private SqlBuilder IssuesBuilder(DateTime currentDate)
        {
            var parameters = new DynamicParameters();
            parameters.Add("currentDate", currentDate, null);

            var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";
            var falseIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "false" : "0";

            return new SqlBuilder(_database.DatabaseType)
            .Select($@"""Issues"".""NewspaperId"" AS NewspaperId,
                             ""Issues"".""SeasonNumber"",
                             COUNT(*) AS TotalIssueCount,
                             SUM(CASE WHEN ""AirDateUtc"" <= @currentDate OR ""IssueFileId"" > 0 THEN 1 ELSE 0 END) AS AvailableIssueCount,
                             SUM(CASE WHEN (""Monitored"" = {trueIndicator} AND ""AirDateUtc"" <= @currentDate) OR ""IssueFileId"" > 0 THEN 1 ELSE 0 END) AS IssueCount,
                             SUM(CASE WHEN ""IssueFileId"" > 0 THEN 1 ELSE 0 END) AS IssueFileCount,
                             SUM(CASE WHEN ""Monitored"" = {trueIndicator} THEN 1 ELSE 0 END) AS MonitoredIssueCount,
                             MIN(CASE WHEN ""AirDateUtc"" < @currentDate OR ""Monitored"" = {falseIndicator} THEN NULL ELSE ""AirDateUtc"" END) AS NextAiringString,
                             MAX(CASE WHEN ""AirDateUtc"" >= @currentDate OR ""Monitored"" = {falseIndicator} THEN NULL ELSE ""AirDateUtc"" END) AS PreviousAiringString,
                             MAX(""AirDate"") AS LastAiredString",
                parameters)
            .GroupBy<Issue>(x => x.NewspaperId)
            .GroupBy<Issue>(x => x.SeasonNumber);
        }

        private SqlBuilder IssueFilesBuilder()
        {
            if (_database.DatabaseType == DatabaseType.SQLite)
            {
                return new SqlBuilder(_database.DatabaseType)
                .Select(@"""NewspaperId"",
                            ""SeasonNumber"",
                            SUM(COALESCE(""Size"", 0)) AS SizeOnDisk,
                            GROUP_CONCAT(""ReleaseGroup"", '|') AS ReleaseGroupsString,
                            GROUP_CONCAT(""ReleaseType"", '|') AS ReleaseTypesString,
                            GROUP_CONCAT(JSON_EXTRACT(""Quality"", '$.quality'), '|') AS IssueFileQualitiesString")
                .GroupBy<IssueFile>(x => x.NewspaperId)
                .GroupBy<IssueFile>(x => x.SeasonNumber);
            }

            return new SqlBuilder(_database.DatabaseType)
                .Select(@"""NewspaperId"",
                            ""SeasonNumber"",
                            SUM(COALESCE(""Size"", 0)) AS SizeOnDisk,
                            string_agg(DISTINCT ""ReleaseGroup"", '|') AS ReleaseGroupsString,
                            string_agg(DISTINCT ""ReleaseType""::text, '|') AS ReleaseTypesString,
                            string_agg(DISTINCT ""Quality""::json->>'quality', '|') AS IssueFileQualitiesString")
                .GroupBy<IssueFile>(x => x.NewspaperId)
                .GroupBy<IssueFile>(x => x.SeasonNumber);
        }
    }
}
