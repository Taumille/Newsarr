using System.Data;
using System.IO;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(57)]
    public class convert_issue_file_path_to_relative : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.Column("RelativePath").OnTable("IssueFiles").AsString().Nullable();

            // TODO: Add unique constraint for newspaper ID and Relative Path
            // TODO: Warn if multiple newspaper share the same path

            Execute.WithConnection(UpdateRelativePaths);
        }

        private void UpdateRelativePaths(IDbConnection conn, IDbTransaction tran)
        {
            using (var getNewspaperCmd = conn.CreateCommand())
            {
                getNewspaperCmd.Transaction = tran;
                getNewspaperCmd.CommandText = "SELECT \"Id\", \"Path\" FROM \"Newspaper\"";
                using (var newspaperReader = getNewspaperCmd.ExecuteReader())
                {
                    while (newspaperReader.Read())
                    {
                        var newspaperId = newspaperReader.GetInt32(0);
                        var newspaperPath = newspaperReader.GetString(1) + Path.DirectorySeparatorChar;

                        using (var updateCmd = conn.CreateCommand())
                        {
                            updateCmd.Transaction = tran;
                            updateCmd.CommandText = "UPDATE \"IssueFiles\" SET \"RelativePath\" = REPLACE(\"Path\", ?, '') WHERE \"NewspaperId\" = ?";
                            updateCmd.AddParameter(newspaperPath);
                            updateCmd.AddParameter(newspaperId);

                            updateCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }
    }
}
