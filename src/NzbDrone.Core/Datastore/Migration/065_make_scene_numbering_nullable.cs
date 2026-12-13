using System;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(65)]
    public class make_scene_numbering_nullable : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Update.Table("Issues").Set(new { AbsoluteIssueNumber = DBNull.Value }).Where(new { AbsoluteIssueNumber = 0 });
            Update.Table("Issues").Set(new { SceneAbsoluteIssueNumber = DBNull.Value }).Where(new { SceneAbsoluteIssueNumber = 0 });
            Update.Table("Issues").Set(new { SceneSeasonNumber = DBNull.Value, SceneIssueNumber = DBNull.Value }).Where(new { SceneSeasonNumber = 0, SceneIssueNumber = 0 });
        }
    }
}
