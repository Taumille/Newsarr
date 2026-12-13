using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(185)]
    public class add_issue_runtime : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Issues").AddColumn("Runtime").AsInt32().WithDefaultValue(0);
        }
    }
}
