using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(217)]
    public class add_mal_and_anilist_ids : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Newspaper").AddColumn("MalIds").AsString().WithDefaultValue("[]");
            Alter.Table("Newspaper").AddColumn("AniListIds").AsString().WithDefaultValue("[]");
        }
    }
}
