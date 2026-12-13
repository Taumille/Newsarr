using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration;

[Migration(234)]
public class add_pending_path_to_newspaper : NzbDroneMigrationBase
{
    protected override void MainDbUpgrade()
    {
        Alter.Table("Newspaper").AddColumn("PendingPath").AsString().Nullable();
    }
}
