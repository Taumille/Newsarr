using System.Collections.Generic;
using System.Data;
using Dapper;
using FluentMigrator;
using Newtonsoft.Json.Linq;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(237)]
    public class pending_releases_season_numbers : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Execute.WithConnection(MoveSeasonNumberToSeasonNumbers);
        }

        private void MoveSeasonNumberToSeasonNumbers(IDbConnection conn, IDbTransaction tran)
        {
            var updated = new List<object>();

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tran;
                cmd.CommandText = "SELECT \"Id\", \"Title\", \"ParsedIssueInfo\" FROM \"PendingReleases\"";

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var id = reader.GetInt32(0);
                        var title = reader.GetString(1);
                        var parsedIssueInfo = Json.Deserialize<JObject>(reader.GetString(2));

                        if (!parsedIssueInfo.TryGetValue("seasonNumber", out var seasonNumber))
                        {
                            continue;
                        }

                        if (parsedIssueInfo["seasonNumbers"] == null)
                        {
                            var parsedSeasonNumbers = Parser.Parser.ParseTitle(title)?.SeasonNumbers;

                            if (parsedSeasonNumbers is { Count: > 0 } && parsedSeasonNumbers[0] == seasonNumber.Value<int?>())
                            {
                                parsedIssueInfo["seasonNumbers"] = new JArray(parsedSeasonNumbers);
                            }
                            else
                            {
                                parsedIssueInfo["seasonNumbers"] = seasonNumber.Type == JTokenType.Integer
                                    ? new JArray(seasonNumber.Value<int>())
                                    : new JArray();
                            }
                        }

                        parsedIssueInfo.Remove("seasonNumber");

                        updated.Add(new
                        {
                            ParsedIssueInfo = parsedIssueInfo.ToJson(),
                            Id = id
                        });
                    }
                }
            }

            var updateSql = "UPDATE \"PendingReleases\" SET \"ParsedIssueInfo\" = @ParsedIssueInfo WHERE \"Id\" = @Id";
            conn.Execute(updateSql, updated, transaction: tran);
        }
    }
}
