using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(19)]
    public class restore_unique_constraints : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // During an earlier version of drone, the indexes weren't recreated during alter table.
            Execute.Sql("DROP INDEX IF EXISTS \"IX_Newspaper_TvdbId\"");
            Execute.Sql("DROP INDEX IF EXISTS \"IX_Newspaper_TitleSlug\"");
            Execute.Sql("DROP INDEX IF EXISTS \"IX_Issues_TvDbIssueId\"");

            Create.Index().OnTable("Newspaper").OnColumn("TvdbId").Unique();
            Create.Index().OnTable("Newspaper").OnColumn("TitleSlug").Unique();
            Create.Index().OnTable("Issues").OnColumn("TvDbIssueId").Unique();
        }
    }
}
