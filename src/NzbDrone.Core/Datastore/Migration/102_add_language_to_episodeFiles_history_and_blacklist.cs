using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using FluentMigrator;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore.Converters;
using NzbDrone.Core.Datastore.Migration.Framework;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(102)]
    public class add_language_to_issueFiles_history_and_blacklist : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("IssueFiles")
                 .AddColumn("Language").AsInt32().NotNullable().WithDefaultValue(0);

            Alter.Table("History")
                 .AddColumn("Language").AsInt32().NotNullable().WithDefaultValue(0);

            Alter.Table("Blacklist")
                 .AddColumn("Language").AsInt32().NotNullable().WithDefaultValue(0);

            Execute.WithConnection(UpdateLanguage);
        }

        private void UpdateLanguage(IDbConnection conn, IDbTransaction tran)
        {
            var languageConverter = new EmbeddedDocumentConverter<List<Language>>(new LanguageIntConverter());

            var profileLanguages = new Dictionary<int, int>();
            using (var getProfileCmd = conn.CreateCommand())
            {
                getProfileCmd.Transaction = tran;
                getProfileCmd.CommandText = "SELECT \"Id\", \"Language\" FROM \"Profiles\"";

                using (var profilesReader = getProfileCmd.ExecuteReader())
                {
                    while (profilesReader.Read())
                    {
                        var profileId = profilesReader.GetInt32(0);
                        var issueLanguage = Language.English.Id;
                        try
                        {
                            issueLanguage = profilesReader.GetInt32(1);
                        }
                        catch (InvalidCastException e)
                        {
                            _logger.Debug("Language field not found in Profiles, using English as default." + e.Message);
                        }

                        profileLanguages[profileId] = issueLanguage;
                    }
                }
            }

            var newspaperLanguages = new Dictionary<int, int>();
            using (var getNewspaperCmd = conn.CreateCommand())
            {
                getNewspaperCmd.Transaction = tran;
                getNewspaperCmd.CommandText = "SELECT \"Id\", \"ProfileId\" FROM \"Newspaper\"";
                using (var newspaperReader = getNewspaperCmd.ExecuteReader())
                {
                    while (newspaperReader.Read())
                    {
                        var newspaperId = newspaperReader.GetInt32(0);
                        var newspaperProfileId = newspaperReader.GetInt32(1);

                        newspaperLanguages[newspaperId] = profileLanguages.GetValueOrDefault(newspaperProfileId, Language.English.Id);
                    }
                }
            }

            foreach (var group in newspaperLanguages.GroupBy(v => v.Value, v => v.Key))
            {
                var language = new List<Language> { Language.FindById(group.Key) };

                var newspaperIds = group.Select(v => v.ToString()).Join(",");

                using (var updateIssueFilesCmd = conn.CreateCommand())
                {
                    updateIssueFilesCmd.Transaction = tran;
                    updateIssueFilesCmd.CommandText = $"UPDATE \"IssueFiles\" SET \"Language\" = ? WHERE \"NewspaperId\" IN ({newspaperIds})";
                    var param = updateIssueFilesCmd.CreateParameter();
                    languageConverter.SetValue(param, language);
                    updateIssueFilesCmd.Parameters.Add(param);

                    updateIssueFilesCmd.ExecuteNonQuery();
                }

                using (var updateHistoryCmd = conn.CreateCommand())
                {
                    updateHistoryCmd.Transaction = tran;
                    updateHistoryCmd.CommandText = $"UPDATE \"History\" SET \"Language\" = ? WHERE \"NewspaperId\" IN ({newspaperIds})";
                    var param = updateHistoryCmd.CreateParameter();
                    languageConverter.SetValue(param, language);
                    updateHistoryCmd.Parameters.Add(param);

                    updateHistoryCmd.ExecuteNonQuery();
                }

                using (var updateBlacklistCmd = conn.CreateCommand())
                {
                    updateBlacklistCmd.Transaction = tran;
                    updateBlacklistCmd.CommandText = $"UPDATE \"Blacklist\" SET \"Language\" = ? WHERE \"NewspaperId\" IN ({newspaperIds})";
                    var param = updateBlacklistCmd.CreateParameter();
                    languageConverter.SetValue(param, language);
                    updateBlacklistCmd.Parameters.Add(param);

                    updateBlacklistCmd.ExecuteNonQuery();
                }
            }
        }
    }
}
