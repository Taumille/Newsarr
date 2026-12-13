using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueRepositoryTests
{
    [TestFixture]
    public class FindIssueFixture : DbTest<IssueRepository, Issue>
    {
        private Issue _issue1;
        private Issue _issue2;

        [SetUp]
        public void Setup()
        {
            _issue1 = Builder<Issue>.CreateNew()
                                       .With(e => e.NewspaperId = 1)
                                       .With(e => e.SeasonNumber = 1)
                                       .With(e => e.SceneSeasonNumber = 2)
                                       .With(e => e.IssueNumber = 3)
                                       .With(e => e.AbsoluteIssueNumber = 3)
                                       .With(e => e.SceneIssueNumber = 4)
                                       .BuildNew();

            _issue2 = Builder<Issue>.CreateNew()
                                        .With(e => e.NewspaperId = 1)
                                        .With(e => e.SeasonNumber = 1)
                                        .With(e => e.SceneSeasonNumber = 2)
                                        .With(e => e.IssueNumber = 4)
                                        .With(e => e.SceneIssueNumber = 4)
                                        .BuildNew();

            _issue1 = Db.Insert(_issue1);
        }

        [Test]
        public void should_find_issue_by_scene_numbering()
        {
            Subject.FindIssuesBySceneNumbering(_issue1.NewspaperId, _issue1.SceneSeasonNumber.Value, _issue1.SceneIssueNumber.Value)
                   .First()
                   .Id
                   .Should()
                   .Be(_issue1.Id);
        }

        [Test]
        public void should_find_issue_by_standard_numbering()
        {
            Subject.Find(_issue1.NewspaperId, _issue1.SeasonNumber, _issue1.IssueNumber)
                   .Id
                   .Should()
                   .Be(_issue1.Id);
        }

        [Test]
        public void should_not_find_issue_that_does_not_exist()
        {
            Subject.Find(_issue1.NewspaperId, _issue1.SeasonNumber + 1, _issue1.IssueNumber)
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_find_issue_by_absolute_numbering()
        {
            Subject.Find(_issue1.NewspaperId, _issue1.AbsoluteIssueNumber.Value)
                .Id
                .Should()
                .Be(_issue1.Id);
        }

        [Test]
        public void should_return_multiple_issue_if_multiple_match_by_scene_numbering()
        {
            _issue2 = Db.Insert(_issue2);

            Subject.FindIssuesBySceneNumbering(_issue1.NewspaperId, _issue1.SceneSeasonNumber.Value, _issue1.SceneIssueNumber.Value)
                   .Should()
                   .HaveCount(2);
        }
    }
}
