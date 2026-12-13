using Dapper;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupDuplicateMetadataFiles : IHousekeepingTask
    {
        private readonly IMainDatabase _database;

        public CleanupDuplicateMetadataFiles(IMainDatabase database)
        {
            _database = database;
        }

        public void Clean()
        {
            DeleteDuplicateNewspaperMetadata();
            DeleteDuplicateIssueMetadata();
            DeleteDuplicateIssueImages();
        }

        private void DeleteDuplicateNewspaperMetadata()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                                     WHERE ""Id"" IN (
                                         SELECT MIN(""Id"") FROM ""MetadataFiles""
                                         WHERE ""Type"" = 1
                                         GROUP BY ""NewspaperId"", ""Consumer""
                                         HAVING COUNT(""NewspaperId"") > 1
                                     )");
        }

        private void DeleteDuplicateIssueMetadata()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                                     WHERE ""Id"" IN (
                                         SELECT MIN(""Id"") FROM ""MetadataFiles""
                                         WHERE ""Type"" = 2
                                         GROUP BY ""IssueFileId"", ""Consumer""
                                         HAVING COUNT(""IssueFileId"") > 1
                                     )");
        }

        private void DeleteDuplicateIssueImages()
        {
            using var mapper = _database.OpenConnection();
            mapper.Execute(@"DELETE FROM ""MetadataFiles""
                                     WHERE ""Id"" IN (
                                         SELECT MIN(""Id"") FROM ""MetadataFiles""
                                         WHERE ""Type"" = 5
                                         GROUP BY ""IssueFileId"", ""Consumer""
                                         HAVING COUNT(""IssueFileId"") > 1
                                     )");
        }
    }
}
