using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedIssueFilesFixture : DbTest<CleanupOrphanedIssueFiles, IssueFile>
    {
        [Test]
        public void should_delete_orphaned_issue_files()
        {
            var issueFile = Builder<IssueFile>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .BuildNew();

            Db.Insert(issueFile);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_issue_files()
        {
            var issueFiles = Builder<IssueFile>.CreateListOfSize(2)
                .All()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .BuildListOfNew();

            Db.InsertMany(issueFiles);

            var issue = Builder<Issue>.CreateNew()
                .With(e => e.IssueFileId = issueFiles.First().Id)
                .BuildNew();

            Db.Insert(issue);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            Db.All<Issue>().Should().Contain(e => e.IssueFileId == AllStoredModels.First().Id);
        }
    }
}
