using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedExtraFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedExtraFiles(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            DeleteOrphanedByNewspaper();
            DeleteOrphanedByIssueFile();
            DeleteWhereIssueFileIsZero();
        }

        private void DeleteOrphanedByNewspaper()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""ExtraFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""ExtraFiles"".""Id"" FROM ""ExtraFiles""
                                     LEFT OUTER JOIN ""Newspaper""
                                     ON ""ExtraFiles"".""NewspaperId"" = ""Newspaper"".""Id""
                                     WHERE ""Newspaper"".""Id"" IS NULL)");
        }

        private void DeleteOrphanedByIssueFile()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""ExtraFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""ExtraFiles"".""Id"" FROM ""ExtraFiles""
                                     LEFT OUTER JOIN ""IssueFiles""
                                     ON ""ExtraFiles"".""IssueFileId"" = ""IssueFiles"".""Id""
                                     WHERE ""ExtraFiles"".""IssueFileId"" > 0
                                     AND ""IssueFiles"".""Id"" IS NULL)");
        }

        private void DeleteWhereIssueFileIsZero()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""ExtraFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""Id"" FROM ""ExtraFiles""
                                     WHERE ""IssueFileId"" = 0)");
        }
    }
}
