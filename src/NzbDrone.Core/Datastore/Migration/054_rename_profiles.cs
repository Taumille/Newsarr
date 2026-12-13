using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(54)]
    public class rename_profiles : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Rename.Table("QualityProfiles").To("Profiles");

            Alter.Table("Profiles").AddColumn("Language").AsInt32().Nullable();
            Alter.Table("Profiles").AddColumn("GrabDelay").AsInt32().Nullable();
            Alter.Table("Profiles").AddColumn("GrabDelayMode").AsInt32().Nullable();
            Update.Table("Profiles").Set(new { Language = 1, GrabDelay = 0, GrabDelayMode = 0 }).AllRows();

            // Rename QualityProfileId in Newspaper
            Alter.Table("Newspaper").AddColumn("ProfileId").AsInt32().Nullable();
            Execute.Sql("UPDATE \"Newspaper\" SET \"ProfileId\" = \"QualityProfileId\"");

            // Add HeldReleases
            Create.TableForModel("PendingReleases")
                  .WithColumn("NewspaperId").AsInt32()
                  .WithColumn("Title").AsString()
                  .WithColumn("Added").AsDateTime()
                  .WithColumn("ParsedIssueInfo").AsString()
                  .WithColumn("Release").AsString();
        }
    }
}
