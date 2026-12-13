using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(151)]
    public class remove_custom_filter_type : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Update.Table("CustomFilters").Set(new { Type = "newspaper" }).Where(new { Type = "newspaperIndex" });
            Update.Table("CustomFilters").Set(new { Type = "newspaper" }).Where(new { Type = "newspaperEditor" });
            Update.Table("CustomFilters").Set(new { Type = "newspaper" }).Where(new { Type = "seasonPass" });
        }
    }
}
