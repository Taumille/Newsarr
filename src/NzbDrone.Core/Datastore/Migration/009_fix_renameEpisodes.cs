using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(9)]
    public class fix_rename_issues : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Delete.Column("SeasonFolderFormat").FromTable("NamingConfig");

            IfDatabase("sqlite").Update.Table("NamingConfig").Set(new { RenameIssues = 1 }).Where(new { RenameIssues = -1 });
            IfDatabase("sqlite").Update.Table("NamingConfig").Set(new { RenameIssues = 0 }).Where(new { RenameIssues = -2 });
        }
    }
}
