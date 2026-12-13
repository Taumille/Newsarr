using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(129)]
    public class add_relative_original_path_to_issue_file : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("IssueFiles").AddColumn("OriginalFilePath").AsString().Nullable();
        }
    }
}
