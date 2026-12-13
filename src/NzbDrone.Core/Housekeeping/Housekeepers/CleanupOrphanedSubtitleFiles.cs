using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedSubtitleFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedSubtitleFiles(IMainDatabase database)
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
            mapper.Execute(@"DELETE FROM ""SubtitleFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""SubtitleFiles"".""Id"" FROM ""SubtitleFiles""
                                     LEFT OUTER JOIN ""Newspaper""
                                     ON ""SubtitleFiles"".""NewspaperId"" = ""Newspaper"".""Id""
                                     WHERE ""Newspaper"".""Id"" IS NULL)");
        }

        private void DeleteOrphanedByIssueFile()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""SubtitleFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""SubtitleFiles"".""Id"" FROM ""SubtitleFiles""
                                     LEFT OUTER JOIN ""IssueFiles""
                                     ON ""SubtitleFiles"".""IssueFileId"" = ""IssueFiles"".""Id""
                                     WHERE ""SubtitleFiles"".""IssueFileId"" > 0
                                     AND ""IssueFiles"".""Id"" IS NULL)");
        }

        private void DeleteWhereIssueFileIsZero()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""SubtitleFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""Id"" FROM ""SubtitleFiles""
                                     WHERE ""IssueFileId"" = 0)");
        }
    }
}
