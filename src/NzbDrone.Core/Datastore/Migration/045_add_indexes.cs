using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(45)]
    public class add_indexes : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.Index().OnTable("Blacklist").OnColumn("NewspaperId");

            Create.Index().OnTable("IssueFiles").OnColumn("NewspaperId");

            Create.Index().OnTable("Issues").OnColumn("IssueFileId");
            Create.Index().OnTable("Issues").OnColumn("NewspaperId");

            Create.Index().OnTable("History").OnColumn("IssueId");
            Create.Index().OnTable("History").OnColumn("Date");

            Create.Index().OnTable("Newspaper").OnColumn("Path");
            Create.Index().OnTable("Newspaper").OnColumn("CleanTitle");
            Create.Index().OnTable("Newspaper").OnColumn("TvRageId");
        }
    }
}
