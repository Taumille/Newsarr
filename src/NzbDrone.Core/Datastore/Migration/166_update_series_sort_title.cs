using System.Data;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(166)]
    public class update_newspaper_sort_title : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Execute.WithConnection(UpdateSortTitles);
        }

        private void UpdateSortTitles(IDbConnection conn, IDbTransaction tran)
        {
            using (var getNewspaperCmd = conn.CreateCommand())
            {
                getNewspaperCmd.Transaction = tran;
                getNewspaperCmd.CommandText = "SELECT \"Id\", \"TvdbId\", \"Title\" FROM \"Newspaper\"";
                using (var newspaperReader = getNewspaperCmd.ExecuteReader())
                {
                    while (newspaperReader.Read())
                    {
                        var id = newspaperReader.GetInt32(0);
                        var tvdbId = newspaperReader.GetInt32(1);
                        var title = newspaperReader.GetString(2);

                        var sortTitle = NewspaperTitleNormalizer.Normalize(title, tvdbId);

                        using (var updateCmd = conn.CreateCommand())
                        {
                            updateCmd.Transaction = tran;
                            updateCmd.CommandText = "UPDATE \"Newspaper\" SET \"SortTitle\" = ? WHERE \"Id\" = ?";
                            updateCmd.AddParameter(sortTitle);
                            updateCmd.AddParameter(id);

                            updateCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }
    }
}
