using System.Collections.Generic;
using System.Data;
using System.Linq;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(29)]
    public class add_formats_to_naming_config : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("NamingConfig").AddColumn("StandardIssueFormat").AsString().Nullable();
            Alter.Table("NamingConfig").AddColumn("DailyIssueFormat").AsString().Nullable();

            Execute.WithConnection(ConvertConfig);
        }

        private void ConvertConfig(IDbConnection conn, IDbTransaction tran)
        {
            using (var namingConfigCmd = conn.CreateCommand())
            {
                namingConfigCmd.Transaction = tran;
                namingConfigCmd.CommandText = "SELECT * FROM \"NamingConfig\" LIMIT 1";
                using (var namingConfigReader = namingConfigCmd.ExecuteReader())
                {
                    var separatorIndex = namingConfigReader.GetOrdinal("Separator");
                    var numberStyleIndex = namingConfigReader.GetOrdinal("NumberStyle");
                    var includeNewspaperTitleIndex = namingConfigReader.GetOrdinal("IncludeNewspaperTitle");
                    var includeIssueTitleIndex = namingConfigReader.GetOrdinal("IncludeIssueTitle");
                    var includeQualityIndex = namingConfigReader.GetOrdinal("IncludeQuality");
                    var replaceSpacesIndex = namingConfigReader.GetOrdinal("ReplaceSpaces");

                    while (namingConfigReader.Read())
                    {
                        var separator = namingConfigReader.GetString(separatorIndex);
                        var numberStyle = namingConfigReader.GetInt32(numberStyleIndex);
                        var includeNewspaperTitle = namingConfigReader.GetBoolean(includeNewspaperTitleIndex);
                        var includeIssueTitle = namingConfigReader.GetBoolean(includeIssueTitleIndex);
                        var includeQuality = namingConfigReader.GetBoolean(includeQualityIndex);
                        var replaceSpaces = namingConfigReader.GetBoolean(replaceSpacesIndex);

                        // Output settings
                        var newspaperTitlePattern = "";
                        var issueTitlePattern = "";
                        var dailyIssuePattern = "{Air-Date}";
                        var qualityFormat = " [{Quality Title}]";

                        if (includeNewspaperTitle)
                        {
                            if (replaceSpaces)
                            {
                                newspaperTitlePattern = "{Newspaper.Title}";
                            }
                            else
                            {
                                newspaperTitlePattern = "{Newspaper Title}";
                            }

                            newspaperTitlePattern += separator;
                        }

                        if (includeIssueTitle)
                        {
                            issueTitlePattern = separator;

                            if (replaceSpaces)
                            {
                                issueTitlePattern += "{Issue.Title}";
                            }
                            else
                            {
                                issueTitlePattern += "{Issue Title}";
                            }
                        }

                        var standardIssueFormat = string.Format("{0}{1}{2}",
                            newspaperTitlePattern,
                            GetNumberStyle(numberStyle).Pattern,
                            issueTitlePattern);

                        var dailyIssueFormat = string.Format("{0}{1}{2}",
                            newspaperTitlePattern,
                            dailyIssuePattern,
                            issueTitlePattern);

                        if (includeQuality)
                        {
                            if (replaceSpaces)
                            {
                                qualityFormat = ".[{Quality.Title}]";
                            }

                            standardIssueFormat += qualityFormat;
                            dailyIssueFormat += qualityFormat;
                        }

                        using (var updateCmd = conn.CreateCommand())
                        {
                            var text = string.Format("UPDATE \"NamingConfig\" " +
                                                     "SET \"StandardIssueFormat\" = '{0}', " +
                                                     "\"DailyIssueFormat\" = '{1}'",
                                                     standardIssueFormat,
                                                     dailyIssueFormat);

                            updateCmd.Transaction = tran;
                            updateCmd.CommandText = text;
                            updateCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        private static readonly List<dynamic> NumberStyles = new List<dynamic>
                                                                            {
                                                                                new
                                                                                    {
                                                                                        Id = 0,
                                                                                        Name = "1x05",
                                                                                        Pattern = "{season}x{issue:00}",
                                                                                        IssueSeparator = "x"
                                                                                    },
                                                                                new
                                                                                    {
                                                                                        Id = 1,
                                                                                        Name = "01x05",
                                                                                        Pattern = "{season:00}x{issue:00}",
                                                                                        IssueSeparator = "x"
                                                                                    },
                                                                                new
                                                                                    {
                                                                                        Id = 2,
                                                                                        Name = "S01E05",
                                                                                        Pattern = "S{season:00}E{issue:00}",
                                                                                        IssueSeparator = "E"
                                                                                    },
                                                                                new
                                                                                    {
                                                                                        Id = 3,
                                                                                        Name = "s01e05",
                                                                                        Pattern = "s{season:00}e{issue:00}",
                                                                                        IssueSeparator = "e"
                                                                                    }
                                                                            };

        private static dynamic GetNumberStyle(int id)
        {
            return NumberStyles.Single(s => s.Id == id);
        }
    }
}
