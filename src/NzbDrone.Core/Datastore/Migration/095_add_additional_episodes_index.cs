using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(95)]
    public class add_additional_issues_index : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Create.Index().OnTable("Issues").OnColumn("NewspaperId").Ascending()
                                              .OnColumn("SeasonNumber").Ascending()
                                              .OnColumn("IssueNumber").Ascending();
        }
    }
}
