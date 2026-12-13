using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(246)]
    public class drop_scene_mapping_season_columns : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // Scene mappings are no longer scoped to a season.
            Delete.Column("SeasonNumber").FromTable("SceneMappings");
            Delete.Column("SceneSeasonNumber").FromTable("SceneMappings");
        }
    }
}
