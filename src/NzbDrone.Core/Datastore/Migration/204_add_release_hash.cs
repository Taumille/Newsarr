using System.Collections.Generic;
using System.Data;
using System.IO;
using Dapper;
using FluentMigrator;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore.Migration.Framework;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(204)]
    public class add_add_release_hash : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("IssueFiles").AddColumn("ReleaseHash").AsString().Nullable();

            Execute.WithConnection(UpdateIssueFiles);
        }

        private void UpdateIssueFiles(IDbConnection conn, IDbTransaction tran)
        {
            var updates = new List<object>();

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tran;
                cmd.CommandText = "SELECT \"Id\", \"SceneName\", \"RelativePath\", \"OriginalFilePath\" FROM \"IssueFiles\"";

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var id = reader.GetInt32(0);
                    var sceneName = reader[1] as string;
                    var relativePath = reader[2] as string;
                    var originalFilePath = reader[3] as string;

                    ParsedIssueInfo parsedIssueInfo = null;

                    var originalTitle = sceneName;

                    if (originalTitle.IsNullOrWhiteSpace() && originalFilePath.IsNotNullOrWhiteSpace())
                    {
                        originalTitle = Path.GetFileNameWithoutExtension(originalFilePath);
                    }

                    if (originalTitle.IsNotNullOrWhiteSpace())
                    {
                        parsedIssueInfo = Parser.Parser.ParseTitle(originalTitle);
                    }

                    if (parsedIssueInfo == null || parsedIssueInfo.ReleaseHash.IsNullOrWhiteSpace())
                    {
                        parsedIssueInfo = Parser.Parser.ParseTitle(Path.GetFileNameWithoutExtension(relativePath));
                    }

                    if (parsedIssueInfo != null && parsedIssueInfo.ReleaseHash.IsNotNullOrWhiteSpace())
                    {
                        updates.Add(new
                        {
                            Id = id,
                            ReleaseHash = parsedIssueInfo.ReleaseHash
                        });
                    }
                }
            }

            if (updates.Count > 0)
            {
                var updateIssueFilesSql = "UPDATE \"IssueFiles\" SET \"ReleaseHash\" = @ReleaseHash WHERE \"Id\" = @Id";
                conn.Execute(updateIssueFilesSql, updates, transaction: tran);
            }
        }
    }
}
