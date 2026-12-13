using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(18)]
    public class remove_duplicates : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Execute.WithConnection(RemoveDuplicates);
        }

        private void RemoveDuplicates(IDbConnection conn, IDbTransaction tran)
        {
            RemoveDuplicateNewspaper<int>(conn, tran, "TvdbId");
            RemoveDuplicateNewspaper<string>(conn, tran, "TitleSlug");

            var duplicatedIssues = GetDuplicates<int>(conn, tran, "Issues", "TvDbIssueId");

            foreach (var duplicate in duplicatedIssues)
            {
                foreach (var issueId in duplicate.OrderBy(c => c.Key).Skip(1).Select(c => c.Key))
                {
                    RemoveIssueRows(conn, tran, issueId);
                }
            }
        }

        private IEnumerable<IGrouping<T, KeyValuePair<int, T>>> GetDuplicates<T>(IDbConnection conn, IDbTransaction tran, string tableName, string columnName)
        {
            var getDuplicates = conn.CreateCommand();
            getDuplicates.Transaction = tran;
            getDuplicates.CommandText = string.Format("SELECT \"Id\", \"{0}\" from \"{1}\"", columnName, tableName);

            var result = new List<KeyValuePair<int, T>>();

            using (var reader = getDuplicates.ExecuteReader())
            {
                while (reader.Read())
                {
                    result.Add(new KeyValuePair<int, T>(reader.GetInt32(0), (T)Convert.ChangeType(reader[1], typeof(T))));
                }
            }

            return result.GroupBy(c => c.Value).Where(g => g.Count() > 1);
        }

        private void RemoveDuplicateNewspaper<T>(IDbConnection conn, IDbTransaction tran, string field)
        {
            var duplicatedNewspaper = GetDuplicates<T>(conn, tran, "Newspaper", field);

            foreach (var duplicate in duplicatedNewspaper)
            {
                foreach (var newspaperId in duplicate.OrderBy(c => c.Key).Skip(1).Select(c => c.Key))
                {
                    RemoveNewspaperRows(conn, tran, newspaperId);
                }
            }
        }

        private void RemoveNewspaperRows(IDbConnection conn, IDbTransaction tran, int newspaperId)
        {
            var deleteCmd = conn.CreateCommand();
            deleteCmd.Transaction = tran;

            deleteCmd.CommandText = string.Format("DELETE FROM \"Newspaper\" WHERE \"Id\" = {0}", newspaperId.ToString());
            deleteCmd.ExecuteNonQuery();

            deleteCmd.CommandText = string.Format("DELETE FROM \"Issues\" WHERE \"NewspaperId\" = {0}", newspaperId.ToString());
            deleteCmd.ExecuteNonQuery();

            deleteCmd.CommandText = string.Format("DELETE FROM \"Seasons\" WHERE \"NewspaperId\" = {0}", newspaperId.ToString());
            deleteCmd.ExecuteNonQuery();

            deleteCmd.CommandText = string.Format("DELETE FROM \"History\" WHERE \"NewspaperId\" = {0}", newspaperId.ToString());
            deleteCmd.ExecuteNonQuery();

            deleteCmd.CommandText = string.Format("DELETE FROM \"IssueFiles\" WHERE \"NewspaperId\" = {0}", newspaperId.ToString());
            deleteCmd.ExecuteNonQuery();
        }

        private void RemoveIssueRows(IDbConnection conn, IDbTransaction tran, int issueId)
        {
            var deleteCmd = conn.CreateCommand();
            deleteCmd.Transaction = tran;

            deleteCmd.CommandText = string.Format("DELETE FROM \"Issues\" WHERE \"Id\" = {0}", issueId.ToString());
            deleteCmd.ExecuteNonQuery();

            deleteCmd.CommandText = string.Format("DELETE FROM \"History\" WHERE \"IssueId\" = {0}", issueId.ToString());
            deleteCmd.ExecuteNonQuery();
        }
    }
}
