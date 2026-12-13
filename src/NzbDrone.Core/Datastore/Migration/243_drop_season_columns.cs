using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(243)]
    public class drop_season_columns : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // Newspapers no longer have a season concept; issues are identified by publication date.
            Delete.Column("SeasonFolder").FromTable("Newspaper");
            Delete.Column("SeasonType").FromTable("Newspaper");
            Delete.Column("Seasons").FromTable("Newspaper");
            Delete.Column("SeasonTypes").FromTable("Newspaper");

            Delete.Column("SeasonNumber").FromTable("Issues");
            Delete.Column("SceneSeasonNumber").FromTable("Issues");
            Delete.Column("AiredAfterSeasonNumber").FromTable("Issues");
            Delete.Column("AiredBeforeSeasonNumber").FromTable("Issues");
            Delete.Column("AiredBeforeIssueNumber").FromTable("Issues");
        }
    }
}
