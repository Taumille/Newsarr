using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(218)]
    public class add_newspaper_metadata_to_series : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Series")
                 .AddColumn("Issn").AsString().Nullable()
                 .AddColumn("IssnL").AsString().Nullable()
                 .AddColumn("PublicationInterval").AsInt32().WithDefaultValue(0)
                 .AddColumn("PublicationDays").AsString().WithDefaultValue("[]")
                 .AddColumn("MetadataSource").AsInt32().WithDefaultValue(0);
        }
    }
}
