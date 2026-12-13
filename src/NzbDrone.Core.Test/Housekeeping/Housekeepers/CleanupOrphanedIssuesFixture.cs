using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedIssuesFixture : DbTest<CleanupOrphanedIssues, Issue>
    {
        [Test]
        public void should_delete_orphaned_issues()
        {
            var issue = Builder<Issue>.CreateNew()
                                          .BuildNew();

            Db.Insert(issue);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_issues()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .BuildNew();

            Db.Insert(newspaper);

            var issues = Builder<Issue>.CreateListOfSize(2)
                                          .TheFirst(1)
                                          .With(e => e.NewspaperId = newspaper.Id)
                                          .BuildListOfNew();

            Db.InsertMany(issues);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(e => e.NewspaperId == newspaper.Id);
        }
    }
}
