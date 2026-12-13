using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(245)]
    public class drop_file_season_columns : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // Issue files and their extras are identified by issue, not season.
            Delete.Column("SeasonNumber").FromTable("ExtraFiles");
            Delete.Column("SeasonNumber").FromTable("SubtitleFiles");
            Delete.Column("SeasonNumber").FromTable("MetadataFiles");

            // SQLite rebuilds the table to drop a column and cannot recreate the
            // expression index on IssueFiles (IX_IssueFiles_QualityId uses json_extract),
            // so drop and recreate it around the column drop on SQLite.
            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql("DROP INDEX IF EXISTS \"IX_IssueFiles_QualityId\";");
            Delete.Column("SeasonNumber").FromTable("IssueFiles");
            IfDatabase(ProcessorIdConstants.SQLite).Execute.Sql("CREATE INDEX \"IX_IssueFiles_QualityId\" ON \"IssueFiles\" (json_extract(\"Quality\", '$.quality'));");
        }
    }
}
