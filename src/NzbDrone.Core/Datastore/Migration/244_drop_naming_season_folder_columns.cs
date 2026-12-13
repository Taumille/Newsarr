using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(244)]
    public class drop_naming_season_folder_columns : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // Newspapers no longer have season folders; issues are named by publication date.
            Delete.Column("SeasonFolderFormat").FromTable("NamingConfig");
            Delete.Column("SpecialsFolderFormat").FromTable("NamingConfig");
        }
    }
}
