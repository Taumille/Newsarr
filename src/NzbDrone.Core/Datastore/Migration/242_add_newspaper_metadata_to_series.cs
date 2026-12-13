using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration;

[Migration(242)]
public class add_newspaper_metadata_to_newspaper : NzbDroneMigrationBase
{
    protected override void MainDbUpgrade()
    {
        Alter.Table("Newspaper")
             .AddColumn("Issn").AsString().Nullable()
             .AddColumn("IssnL").AsString().Nullable()
             .AddColumn("PublicationInterval").AsInt32().WithDefaultValue(0)
             .AddColumn("PublicationDays").AsString().Nullable();
    }
}
