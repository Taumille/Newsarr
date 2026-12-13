using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(73)]
    public class clear_ratings : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Update.Table("Newspaper")
                  .Set(new { Ratings = "{}" })
                  .AllRows();

            Update.Table("Issues")
                  .Set(new { Ratings = "{}" })
                  .AllRows();
        }
    }
}
