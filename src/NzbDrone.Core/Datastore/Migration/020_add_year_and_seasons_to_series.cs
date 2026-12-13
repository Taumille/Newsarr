using System.Collections.Generic;
using System.Data;
using FluentMigrator;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(20)]
    public class add_year_and_seasons_to_newspaper : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Newspaper").AddColumn("Year").AsInt32().Nullable();
            Alter.Table("Newspaper").AddColumn("Seasons").AsString().Nullable();

            Execute.WithConnection(ConvertSeasons);
        }

        private void ConvertSeasons(IDbConnection conn, IDbTransaction tran)
        {
            using (var allNewspaperCmd = conn.CreateCommand())
            {
                allNewspaperCmd.Transaction = tran;
                allNewspaperCmd.CommandText = "SELECT \"Id\" FROM \"Newspaper\"";
                using (var allNewspaperReader = allNewspaperCmd.ExecuteReader())
                {
                    while (allNewspaperReader.Read())
                    {
                        var newspaperId = allNewspaperReader.GetInt32(0);
                        var seasons = new List<dynamic>();

                        using (var seasonsCmd = conn.CreateCommand())
                        {
                            seasonsCmd.Transaction = tran;
                            seasonsCmd.CommandText = $"SELECT \"SeasonNumber\", \"Monitored\" FROM \"Seasons\" WHERE \"NewspaperId\" = {newspaperId}";

                            using (var seasonReader = seasonsCmd.ExecuteReader())
                            {
                                while (seasonReader.Read())
                                {
                                    var seasonNumber = seasonReader.GetInt32(0);
                                    var monitored = seasonReader.GetBoolean(1);

                                    if (seasonNumber == 0)
                                    {
                                        monitored = false;
                                    }

                                    seasons.Add(new { seasonNumber, monitored });
                                }
                            }
                        }

                        using (var updateCmd = conn.CreateCommand())
                        {
                            var text = $"UPDATE \"Newspaper\" SET \"Seasons\" = '{seasons.ToJson()}' WHERE \"Id\" = {newspaperId}";

                            updateCmd.Transaction = tran;
                            updateCmd.CommandText = text;
                            updateCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }
    }
}
