using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Statistics;

public interface IStatisticsRepository
{
    LibraryStatistics GetLibraryStatistics(StatisticsFilter filter = null);
}

public class StatisticsRepository : IStatisticsRepository
{
    private const string _selectNewspaperTemplate = "SELECT /**select**/ FROM \"Newspaper\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectIssuesTemplate = "SELECT /**select**/ FROM \"Issues\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectIssueFilesTemplate = "SELECT /**select**/ FROM \"IssueFiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectQualityProfilesTemplate = "SELECT /**select**/ FROM \"QualityProfiles\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";
    private const string _selectTagsTemplate = "SELECT /**select**/ FROM \"Tags\" /**join**/ /**innerjoin**/ /**leftjoin**/ /**where**/ /**groupby**/ /**having**/ /**orderby**/";

    private readonly IMainDatabase _database;

    public StatisticsRepository(IMainDatabase database)
    {
        _database = database;
    }

    public LibraryStatistics GetLibraryStatistics(StatisticsFilter filter = null)
    {
        var currentDate = DateTime.UtcNow;
        var newspaperFilter = BuildNewspaperFilter(filter);

        var newspaperCounts = QuerySingle<NewspaperCounts>(NewspaperBuilder(newspaperFilter), _selectNewspaperTemplate);
        var completedNewspaperCounts = QueryGrouped<CompletedNewspaperCounts>(
            CompletedNewspaperBuilder(currentDate, newspaperFilter),
            _selectIssuesTemplate,
            @"COALESCE(SUM(CASE WHEN ""IssueCount"" > 0 AND ""IssueCount"" = ""IssueFileCount"" THEN 1 ELSE 0 END), 0) AS CompletedNewspaperCount");
        var seasonCounts = QueryGrouped<SeasonCounts>(
            SeasonsBuilder(currentDate, newspaperFilter),
            _selectIssuesTemplate,
            @"COUNT(*) AS SeasonCount, COALESCE(SUM(CASE WHEN ""IssueCount"" > 0 AND ""IssueCount"" = ""IssueFileCount"" THEN 1 ELSE 0 END), 0) AS CompletedSeasonCount");
        var issueCounts = QuerySingle<IssueCounts>(IssuesBuilder(currentDate, newspaperFilter), _selectIssuesTemplate);
        var issueFileCounts = QuerySingle<IssueFileCounts>(IssueFilesBuilder(newspaperFilter), _selectIssueFilesTemplate);
        var qualityProfileCounts = Query<QualityProfileCounts>(QualityProfilesBuilder(newspaperFilter), _selectQualityProfilesTemplate);
        var qualityProfileFileCounts = Query<QualityProfileFileCounts>(IssueFilesPerProfileBuilder(newspaperFilter), _selectIssueFilesTemplate);
        var qualityCounts = Query<QualityCounts>(IssueFilesPerQualityBuilder(newspaperFilter), _selectIssueFilesTemplate);
        var tagCounts = Query<TagCounts>(TagsBuilder(newspaperFilter), _selectTagsTemplate);
        var tagFileCounts = Query<TagFileCounts>(IssueFilesPerTagBuilder(newspaperFilter), _selectIssueFilesTemplate);

        return new LibraryStatistics
        {
            NewspaperCount = newspaperCounts.NewspaperCount,
            MonitoredNewspaperCount = newspaperCounts.MonitoredNewspaperCount,
            CompletedNewspaperCount = completedNewspaperCounts.CompletedNewspaperCount,
            ContinuingNewspaperCount = newspaperCounts.ContinuingNewspaperCount,
            EndedNewspaperCount = newspaperCounts.EndedNewspaperCount,
            UpcomingNewspaperCount = newspaperCounts.UpcomingNewspaperCount,
            DeletedNewspaperCount = newspaperCounts.DeletedNewspaperCount,
            StandardNewspaperCount = newspaperCounts.StandardNewspaperCount,
            DailyNewspaperCount = newspaperCounts.DailyNewspaperCount,
            AnimeNewspaperCount = newspaperCounts.AnimeNewspaperCount,
            SeasonCount = seasonCounts.SeasonCount,
            CompletedSeasonCount = seasonCounts.CompletedSeasonCount,
            TotalIssueCount = issueCounts.TotalIssueCount,
            MonitoredIssueCount = issueCounts.MonitoredIssueCount,
            DownloadedIssueCount = issueCounts.DownloadedIssueCount,
            MissingIssueCount = issueCounts.MissingIssueCount,
            UnairedIssueCount = issueCounts.UnairedIssueCount,
            IssueFileCount = issueFileCounts.IssueFileCount,
            SizeOnDisk = issueFileCounts.SizeOnDisk,
            QualityProfileStatistics = MapQualityProfileStatistics(qualityProfileCounts, qualityProfileFileCounts),
            QualityStatistics = MapQualityStatistics(qualityCounts),
            TagStatistics = MapTagStatistics(tagCounts, tagFileCounts)
        };
    }

    private NewspaperFilter BuildNewspaperFilter(StatisticsFilter filter)
    {
        if (filter == null)
        {
            return null;
        }

        var conditions = new List<string>();
        var parameters = new DynamicParameters();

        if (filter.RootFolderPaths?.Count > 0)
        {
            var pathConditions = new List<string>();

            for (var i = 0; i < filter.RootFolderPaths.Count; i++)
            {
                // Ensure a trailing separator so '/tv' doesn't match newspaper under '/tv2'
                var path = filter.RootFolderPaths[i];
                var separator = path.Contains('\\') ? '\\' : '/';
                var pathPrefix = path.TrimEnd('/', '\\') + separator;

                // SUBSTR instead of LIKE so characters in the path aren't treated as wildcards
                pathConditions.Add($@"SUBSTR(""Newspaper"".""Path"", 1, @pathPrefixLength{i}) = @pathPrefix{i}");
                parameters.Add($"pathPrefix{i}", pathPrefix, null);
                parameters.Add($"pathPrefixLength{i}", pathPrefix.Length, null);
            }

            conditions.Add(BuildConditionGroup(pathConditions, filter.RootFolderPathsNot));
        }

        if (filter.TagIds?.Count > 0)
        {
            var tagConditions = new List<string>();

            for (var i = 0; i < filter.TagIds.Count; i++)
            {
                tagConditions.Add(NewspaperHasTagExpression($"@tagIdFilter{i}"));
                parameters.Add($"tagIdFilter{i}", filter.TagIds[i], null);
            }

            conditions.Add(BuildConditionGroup(tagConditions, filter.TagIdsNot));
        }

        if (filter.QualityProfileIds?.Count > 0)
        {
            var profileConditions = new List<string>();

            for (var i = 0; i < filter.QualityProfileIds.Count; i++)
            {
                profileConditions.Add($@"""Newspaper"".""QualityProfileId"" = @qualityProfileIdFilter{i}");
                parameters.Add($"qualityProfileIdFilter{i}", filter.QualityProfileIds[i], null);
            }

            conditions.Add(BuildConditionGroup(profileConditions, filter.QualityProfileIdsNot));
        }

        if (filter.Monitored.HasValue)
        {
            conditions.Add(@"""Newspaper"".""Monitored"" = @monitoredFilter");
            parameters.Add("monitoredFilter", filter.Monitored.Value, null);
        }

        if (filter.NewspaperTypes?.Count > 0)
        {
            var newspaperTypeConditions = new List<string>();

            for (var i = 0; i < filter.NewspaperTypes.Count; i++)
            {
                newspaperTypeConditions.Add($@"""Newspaper"".""NewspaperType"" = @newspaperTypeFilter{i}");
                parameters.Add($"newspaperTypeFilter{i}", (int)filter.NewspaperTypes[i], null);
            }

            conditions.Add(BuildConditionGroup(newspaperTypeConditions, filter.NewspaperTypesNot));
        }

        if (conditions.Count == 0)
        {
            return null;
        }

        return new NewspaperFilter
        {
            Condition = string.Join(" AND ", conditions),
            Parameters = parameters
        };
    }

    private static string BuildConditionGroup(List<string> conditions, bool negate)
    {
        var group = $"({string.Join(" OR ", conditions)})";

        return negate ? $"NOT {group}" : group;
    }

    private static List<QualityProfileStatistics> MapQualityProfileStatistics(List<QualityProfileCounts> profileCounts, List<QualityProfileFileCounts> fileCounts)
    {
        var fileCountsByProfile = fileCounts.ToDictionary(f => f.QualityProfileId);

        return profileCounts.Select(p =>
        {
            var files = fileCountsByProfile.GetValueOrDefault(p.QualityProfileId);

            return new QualityProfileStatistics
            {
                QualityProfileId = p.QualityProfileId,
                Name = p.Name,
                NewspaperCount = p.NewspaperCount,
                IssueFileCount = files?.IssueFileCount ?? 0,
                SizeOnDisk = files?.SizeOnDisk ?? 0
            };
        }).ToList();
    }

    private static List<TagStatistics> MapTagStatistics(List<TagCounts> tagCounts, List<TagFileCounts> fileCounts)
    {
        var fileCountsByTag = fileCounts.ToDictionary(f => f.TagId);

        return tagCounts.Select(t =>
        {
            var files = fileCountsByTag.GetValueOrDefault(t.TagId);

            return new TagStatistics
            {
                TagId = t.TagId,
                Label = t.Label,
                NewspaperCount = t.NewspaperCount,
                IssueFileCount = files?.IssueFileCount ?? 0,
                SizeOnDisk = files?.SizeOnDisk ?? 0
            };
        }).ToList();
    }

    private static List<QualityStatistics> MapQualityStatistics(List<QualityCounts> qualityCounts)
    {
        return qualityCounts.OrderBy(q => q.QualityId)
                            .Select(q => new QualityStatistics
                            {
                                Quality = Quality.FindById(q.QualityId),
                                IssueFileCount = q.IssueFileCount,
                                SizeOnDisk = q.SizeOnDisk
                            })
                            .ToList();
    }

    private T QuerySingle<T>(SqlBuilder builder, string template)
    {
        return Query<T>(builder, template).Single();
    }

    private List<T> Query<T>(SqlBuilder builder, string template)
    {
        var sql = builder.AddTemplate(template).LogQuery();

        using var conn = _database.OpenConnection();

        return conn.Query<T>(sql.RawSql, sql.Parameters).ToList();
    }

    private T QueryGrouped<T>(SqlBuilder builder, string template, string outerSelect)
    {
        var sql = builder.AddTemplate(template).LogQuery();
        var wrappedSql = $"SELECT {outerSelect} FROM ({sql.RawSql}) AS \"Grouped\"";

        using var conn = _database.OpenConnection();

        return conn.Query<T>(wrappedSql, sql.Parameters).Single();
    }

    // Per-group sums matching the newspaper statistics IssueCount semantics
    private SqlBuilder IssueProgressBuilder(DateTime currentDate)
    {
        var parameters = new DynamicParameters();
        parameters.Add("currentDate", currentDate, null);

        var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";

        return new SqlBuilder(_database.DatabaseType)
            .Select($@"SUM(CASE WHEN (""Issues"".""Monitored"" = {trueIndicator} AND ""Issues"".""AirDateUtc"" <= @currentDate) OR ""Issues"".""IssueFileId"" > 0 THEN 1 ELSE 0 END) AS ""IssueCount"",
                         SUM(CASE WHEN ""Issues"".""IssueFileId"" > 0 THEN 1 ELSE 0 END) AS ""IssueFileCount""",
                parameters);
    }

    private SqlBuilder CompletedNewspaperBuilder(DateTime currentDate, NewspaperFilter newspaperFilter)
    {
        var builder = IssueProgressBuilder(currentDate)
            .GroupBy(@"""Issues"".""NewspaperId""");

        if (newspaperFilter != null)
        {
            builder.Join<Issue, Newspaper>((e, s) => e.NewspaperId == s.Id)
                   .Where(newspaperFilter.Condition, newspaperFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder SeasonsBuilder(DateTime currentDate, NewspaperFilter newspaperFilter)
    {
        var builder = IssueProgressBuilder(currentDate)
            .Where(@"""Issues"".""SeasonNumber"" > 0")
            .GroupBy(@"""Issues"".""NewspaperId"", ""Issues"".""SeasonNumber""");

        if (newspaperFilter != null)
        {
            builder.Join<Issue, Newspaper>((e, s) => e.NewspaperId == s.Id)
                   .Where(newspaperFilter.Condition, newspaperFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder NewspaperBuilder(NewspaperFilter newspaperFilter)
    {
        var parameters = new DynamicParameters();
        parameters.Add("continuing", (int)NewspaperStatusType.Continuing, null);
        parameters.Add("ended", (int)NewspaperStatusType.Ended, null);
        parameters.Add("upcoming", (int)NewspaperStatusType.Upcoming, null);
        parameters.Add("deleted", (int)NewspaperStatusType.Deleted, null);
        parameters.Add("standard", (int)NewspaperTypes.Standard, null);
        parameters.Add("daily", (int)NewspaperTypes.Daily, null);
        parameters.Add("anime", (int)NewspaperTypes.Anime, null);

        var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";

        var builder = new SqlBuilder(_database.DatabaseType)
            .Select($@"COUNT(*) AS NewspaperCount,
                         COALESCE(SUM(CASE WHEN ""Monitored"" = {trueIndicator} THEN 1 ELSE 0 END), 0) AS MonitoredNewspaperCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @continuing THEN 1 ELSE 0 END), 0) AS ContinuingNewspaperCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @ended THEN 1 ELSE 0 END), 0) AS EndedNewspaperCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @upcoming THEN 1 ELSE 0 END), 0) AS UpcomingNewspaperCount,
                         COALESCE(SUM(CASE WHEN ""Status"" = @deleted THEN 1 ELSE 0 END), 0) AS DeletedNewspaperCount,
                         COALESCE(SUM(CASE WHEN ""NewspaperType"" = @standard THEN 1 ELSE 0 END), 0) AS StandardNewspaperCount,
                         COALESCE(SUM(CASE WHEN ""NewspaperType"" = @daily THEN 1 ELSE 0 END), 0) AS DailyNewspaperCount,
                         COALESCE(SUM(CASE WHEN ""NewspaperType"" = @anime THEN 1 ELSE 0 END), 0) AS AnimeNewspaperCount",
                parameters);

        if (newspaperFilter != null)
        {
            builder.Where(newspaperFilter.Condition, newspaperFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder IssuesBuilder(DateTime currentDate, NewspaperFilter newspaperFilter)
    {
        var parameters = new DynamicParameters();
        parameters.Add("currentDate", currentDate, null);

        var trueIndicator = _database.DatabaseType == DatabaseType.PostgreSQL ? "true" : "1";

        var builder = new SqlBuilder(_database.DatabaseType)
            .Select($@"COUNT(*) AS TotalIssueCount,
                         COALESCE(SUM(CASE WHEN ""Issues"".""Monitored"" = {trueIndicator} THEN 1 ELSE 0 END), 0) AS MonitoredIssueCount,
                         COALESCE(SUM(CASE WHEN ""Issues"".""IssueFileId"" > 0 THEN 1 ELSE 0 END), 0) AS DownloadedIssueCount,
                         COALESCE(SUM(CASE WHEN ""Issues"".""IssueFileId"" = 0 AND ""Issues"".""Monitored"" = {trueIndicator} AND ""Newspaper"".""Monitored"" = {trueIndicator} AND ""Issues"".""AirDateUtc"" <= @currentDate THEN 1 ELSE 0 END), 0) AS MissingIssueCount,
                         COALESCE(SUM(CASE WHEN ""Issues"".""IssueFileId"" = 0 AND (""Issues"".""AirDateUtc"" IS NULL OR ""Issues"".""AirDateUtc"" > @currentDate) THEN 1 ELSE 0 END), 0) AS UnairedIssueCount",
                parameters)
            .Join<Issue, Newspaper>((e, s) => e.NewspaperId == s.Id);

        if (newspaperFilter != null)
        {
            builder.Where(newspaperFilter.Condition, newspaperFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder IssueFilesBuilder(NewspaperFilter newspaperFilter)
    {
        var builder = new SqlBuilder(_database.DatabaseType)
            .Select(@"COUNT(*) AS IssueFileCount,
                        COALESCE(SUM(COALESCE(""IssueFiles"".""Size"", 0)), 0) AS SizeOnDisk");

        if (newspaperFilter != null)
        {
            builder.Join<IssueFile, Newspaper>((f, s) => f.NewspaperId == s.Id)
                   .Where(newspaperFilter.Condition, newspaperFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder QualityProfilesBuilder(NewspaperFilter newspaperFilter)
    {
        // Filtering in the join keeps profiles without matching newspaper in the results
        var newspaperJoin = @"""Newspaper"" ON ""Newspaper"".""QualityProfileId"" = ""QualityProfiles"".""Id""";

        if (newspaperFilter != null)
        {
            newspaperJoin += $" AND {newspaperFilter.Condition}";
        }

        return new SqlBuilder(_database.DatabaseType)
            .Select(@"""QualityProfiles"".""Id"" AS QualityProfileId,
                        ""QualityProfiles"".""Name"" AS Name,
                        COUNT(""Newspaper"".""Id"") AS NewspaperCount")
            .LeftJoin(newspaperJoin, newspaperFilter?.Parameters)
            .GroupBy(@"""QualityProfiles"".""Id"", ""QualityProfiles"".""Name""")
            .OrderBy(@"""QualityProfiles"".""Name""");
    }

    private SqlBuilder IssueFilesPerProfileBuilder(NewspaperFilter newspaperFilter)
    {
        var builder = new SqlBuilder(_database.DatabaseType)
            .Select(@"""Newspaper"".""QualityProfileId"" AS QualityProfileId,
                        COUNT(*) AS IssueFileCount,
                        COALESCE(SUM(COALESCE(""IssueFiles"".""Size"", 0)), 0) AS SizeOnDisk")
            .Join<IssueFile, Newspaper>((f, s) => f.NewspaperId == s.Id)
            .GroupBy(@"""Newspaper"".""QualityProfileId""");

        if (newspaperFilter != null)
        {
            builder.Where(newspaperFilter.Condition, newspaperFilter.Parameters);
        }

        return builder;
    }

    private string NewspaperHasTagExpression(string tagId)
    {
        return _database.DatabaseType == DatabaseType.PostgreSQL
            ? $@"COALESCE(""Newspaper"".""Tags"", '[]')::jsonb @> jsonb_build_array({tagId})"
            : $@"EXISTS (SELECT 1 FROM json_each(COALESCE(""Newspaper"".""Tags"", '[]')) AS ""newspaperTag"" WHERE ""newspaperTag"".""value"" = {tagId})";
    }

    private SqlBuilder TagsBuilder(NewspaperFilter newspaperFilter)
    {
        // Filtering in the join keeps tags without matching newspaper in the results
        var newspaperJoin = $@"""Newspaper"" ON {NewspaperHasTagExpression(@"""Tags"".""Id""")}";

        if (newspaperFilter != null)
        {
            newspaperJoin += $" AND {newspaperFilter.Condition}";
        }

        return new SqlBuilder(_database.DatabaseType)
            .Select(@"""Tags"".""Id"" AS TagId,
                        ""Tags"".""Label"" AS Label,
                        COUNT(""Newspaper"".""Id"") AS NewspaperCount")
            .LeftJoin(newspaperJoin, newspaperFilter?.Parameters)
            .GroupBy(@"""Tags"".""Id"", ""Tags"".""Label""")
            .OrderBy(@"""Tags"".""Label""");
    }

    private SqlBuilder IssueFilesPerTagBuilder(NewspaperFilter newspaperFilter)
    {
        var builder = new SqlBuilder(_database.DatabaseType)
            .Select(@"""Tags"".""Id"" AS TagId,
                        COUNT(*) AS IssueFileCount,
                        COALESCE(SUM(COALESCE(""IssueFiles"".""Size"", 0)), 0) AS SizeOnDisk")
            .Join<IssueFile, Newspaper>((f, s) => f.NewspaperId == s.Id)
            .Join($@"""Tags"" ON {NewspaperHasTagExpression(@"""Tags"".""Id""")}")
            .GroupBy(@"""Tags"".""Id""");

        if (newspaperFilter != null)
        {
            builder.Where(newspaperFilter.Condition, newspaperFilter.Parameters);
        }

        return builder;
    }

    private SqlBuilder IssueFilesPerQualityBuilder(NewspaperFilter newspaperFilter)
    {
        var qualityExpression = _database.DatabaseType == DatabaseType.PostgreSQL
            ? @"(""IssueFiles"".""Quality""::json->>'quality')::int"
            : @"CAST(JSON_EXTRACT(""IssueFiles"".""Quality"", '$.quality') AS INTEGER)";

        var builder = new SqlBuilder(_database.DatabaseType)
            .Select($@"{qualityExpression} AS QualityId,
                        COUNT(*) AS IssueFileCount,
                        COALESCE(SUM(COALESCE(""IssueFiles"".""Size"", 0)), 0) AS SizeOnDisk")
            .GroupBy(qualityExpression);

        if (newspaperFilter != null)
        {
            builder.Join<IssueFile, Newspaper>((f, s) => f.NewspaperId == s.Id)
                   .Where(newspaperFilter.Condition, newspaperFilter.Parameters);
        }

        return builder;
    }

    private class NewspaperFilter
    {
        public string Condition { get; set; }
        public DynamicParameters Parameters { get; set; }
    }

    private class NewspaperCounts
    {
        public int NewspaperCount { get; set; }
        public int MonitoredNewspaperCount { get; set; }
        public int ContinuingNewspaperCount { get; set; }
        public int EndedNewspaperCount { get; set; }
        public int UpcomingNewspaperCount { get; set; }
        public int DeletedNewspaperCount { get; set; }
        public int StandardNewspaperCount { get; set; }
        public int DailyNewspaperCount { get; set; }
        public int AnimeNewspaperCount { get; set; }
    }

    private class CompletedNewspaperCounts
    {
        public int CompletedNewspaperCount { get; set; }
    }

    private class SeasonCounts
    {
        public int SeasonCount { get; set; }
        public int CompletedSeasonCount { get; set; }
    }

    private class IssueCounts
    {
        public int TotalIssueCount { get; set; }
        public int MonitoredIssueCount { get; set; }
        public int DownloadedIssueCount { get; set; }
        public int MissingIssueCount { get; set; }
        public int UnairedIssueCount { get; set; }
    }

    private class IssueFileCounts
    {
        public int IssueFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class QualityProfileCounts
    {
        public int QualityProfileId { get; set; }
        public string Name { get; set; }
        public int NewspaperCount { get; set; }
    }

    private class QualityProfileFileCounts
    {
        public int QualityProfileId { get; set; }
        public int IssueFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class QualityCounts
    {
        public int QualityId { get; set; }
        public int IssueFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    private class TagCounts
    {
        public int TagId { get; set; }
        public string Label { get; set; }
        public int NewspaperCount { get; set; }
    }

    private class TagFileCounts
    {
        public int TagId { get; set; }
        public int IssueFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }
}
