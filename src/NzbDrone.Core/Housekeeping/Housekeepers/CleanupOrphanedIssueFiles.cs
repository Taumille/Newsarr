using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupOrphanedIssueFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupOrphanedIssueFiles(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""IssueFiles""
                                     WHERE ""Id"" IN (
                                     SELECT ""IssueFiles"".""Id"" FROM ""IssueFiles""
                                     LEFT OUTER JOIN ""Issues""
                                     ON ""IssueFiles"".""Id"" = ""Issues"".""IssueFileId""
                                     WHERE ""Issues"".""Id"" IS NULL)");
        }
    }
}
