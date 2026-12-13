using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(247)]
    public class drop_season_pack_columns : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // Season packs are no longer a concept in Newsarr.
            Delete.Column("SeasonSearchMaximumSingleIssueAge").FromTable("Indexers");
            Delete.Column("SeasonFolder").FromTable("ImportLists");
            Delete.Column("AllowSeasonPackWithoutAllIssuesAired").FromTable("ReleaseProfiles");
        }
    }
}
