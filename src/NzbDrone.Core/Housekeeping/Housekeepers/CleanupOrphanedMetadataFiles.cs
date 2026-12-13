using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedMetadataFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedMetadataFiles(IMainDatabase database)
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
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""MetadataFiles"".""Id"" FROM ""MetadataFiles""
                                     LEFT OUTER JOIN ""Newspaper""
                                     ON ""MetadataFiles"".""NewspaperId"" = ""Newspaper"".""Id""
                                     WHERE ""Newspaper"".""Id"" IS NULL)");
        }

        private void DeleteOrphanedByIssueFile()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""MetadataFiles"".""Id"" FROM ""MetadataFiles""
                                     LEFT OUTER JOIN ""IssueFiles""
                                     ON ""MetadataFiles"".""IssueFileId"" = ""IssueFiles"".""Id""
                                     WHERE ""MetadataFiles"".""IssueFileId"" > 0
                                     AND ""IssueFiles"".""Id"" IS NULL)");
        }

        private void DeleteWhereIssueFileIsZero()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""Id"" FROM ""MetadataFiles""
                                     WHERE ""Type"" IN (2, 5)
                                     AND ""IssueFileId"" = 0)");
        }
    }
}
