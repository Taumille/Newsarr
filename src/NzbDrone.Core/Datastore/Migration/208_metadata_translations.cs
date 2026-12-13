using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(208)]
    public class metadata_translations : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("ImportLists").AddColumn("Language").AsInt32().Nullable().WithDefaultValue(1);
            Alter.Table("Newspaper").AddColumn("Language").AsInt32().Nullable().WithDefaultValue(1);

            Alter.Table("Newspaper").AddColumn("OriginalTitle").AsString().Nullable();
            Alter.Table("Newspaper").AddColumn("CleanOriginalTitle").AsString().Nullable();
            Alter.Table("Newspaper").AddColumn("SeasonType").AsString().Nullable().WithDefaultValue("official");
            Alter.Table("Newspaper").AddColumn("SeasonTypes").AsString().Nullable().WithDefaultValue("[]");

            Create.Index().OnTable("Newspaper").OnColumn("CleanOriginalTitle");

            Create.TableForModel("NewspaperTranslations")
                .WithColumn("NewspaperId").AsInt32()
                .WithColumn("Title").AsString().Nullable()
                .WithColumn("CleanTitle").AsString().Nullable()
                .WithColumn("Overview").AsString().Nullable()
                .WithColumn("Language").AsInt32();

            Create.Index().OnTable("NewspaperTranslations").OnColumn("NewspaperId");

            Update.Table("Newspaper")
                .Set(new { LastInfoSync = "2026-01-01 00:00:00" })
                .AllRows();
        }
    }
}
