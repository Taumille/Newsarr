using System.Data;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(53)]
    public class add_newspaper_sorttitle : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.Column("SortTitle").OnTable("Newspaper").AsString().Nullable();

            Execute.WithConnection(SetSortTitles);
        }

        private void SetSortTitles(IDbConnection conn, IDbTransaction tran)
        {
            using (var getNewspaperCmd = conn.CreateCommand())
            {
                getNewspaperCmd.Transaction = tran;
                getNewspaperCmd.CommandText = "SELECT \"Id\", \"Title\" FROM \"Newspaper\"";
                using (var newspaperReader = getNewspaperCmd.ExecuteReader())
                {
                    while (newspaperReader.Read())
                    {
                        var id = newspaperReader.GetInt32(0);
                        var title = newspaperReader.GetString(1);

                        var sortTitle = Parser.Parser.NormalizeTitle(title).ToLower();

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
