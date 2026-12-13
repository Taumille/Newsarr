using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(77)]
    public class add_add_options_to_newspaper : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Newspaper").AddColumn("AddOptions").AsString().Nullable();
        }
    }
}
