using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(35)]
    public class add_newspaper_folder_format_to_naming_config : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("NamingConfig").AddColumn("NewspaperFolderFormat").AsString().Nullable();

            Update.Table("NamingConfig").Set(new { NewspaperFolderFormat = "{Newspaper Title}" }).AllRows();
        }
    }
}
