using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.History;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedHistoryItemsFixture : DbTest<CleanupOrphanedHistoryItems, IssueHistory>
    {
        private Newspaper _newspaper;
        private Issue _issue;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .BuildNew();

            _issue = Builder<Issue>.CreateNew()
                                       .BuildNew();
        }

        private void GivenNewspaper()
        {
            Db.Insert(_newspaper);
        }

        private void GivenIssue()
        {
            Db.Insert(_issue);
        }

        [Test]
        public void should_delete_orphaned_items_by_newspaper()
        {
            GivenIssue();

            var history = Builder<IssueHistory>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .With(h => h.IssueId = _issue.Id)
                .BuildNew();
            Db.Insert(history);

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_delete_orphaned_items_by_issue()
        {
            GivenNewspaper();

            var history = Builder<IssueHistory>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .With(h => h.NewspaperId = _newspaper.Id)
                .BuildNew();
            Db.Insert(history);

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_data_by_newspaper()
        {
            GivenNewspaper();
            GivenIssue();

            var history = Builder<IssueHistory>.CreateListOfSize(2)
                .All()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .With(h => h.IssueId = _issue.Id)
                .TheFirst(1)
                .With(h => h.NewspaperId = _newspaper.Id)
                .BuildListOfNew();

            Db.InsertMany(history);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(h => h.NewspaperId == _newspaper.Id);
        }

        [Test]
        public void should_not_delete_unorphaned_data_by_issue()
        {
            GivenNewspaper();
            GivenIssue();

            var history = Builder<IssueHistory>.CreateListOfSize(2)
                .All()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .With(h => h.NewspaperId = _newspaper.Id)
                .TheFirst(1)
                .With(h => h.IssueId = _issue.Id)
                .BuildListOfNew();

            Db.InsertMany(history);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(h => h.IssueId == _issue.Id);
        }
    }
}
