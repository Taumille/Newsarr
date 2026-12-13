using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueServiceTests
{
    [TestFixture]
    public class ByAirDateFixture : CoreTest<IssueService>
    {
        private const int SERIES_ID = 1;
        private const string AIR_DATE = "2014-04-02";

        private Issue CreateIssue(int seasonNumber, int issueNumber)
        {
            var issue = Builder<Issue>.CreateNew()
                                          .With(e => e.NewspaperId = 1)
                                          .With(e => e.SeasonNumber = seasonNumber)
                                          .With(e => e.IssueNumber = issueNumber)
                                          .With(e => e.AirDate = AIR_DATE)
                                          .BuildNew();

            return issue;
        }

        private void GivenIssues(params Issue[] issues)
        {
            Mocker.GetMock<IIssueRepository>()
                  .Setup(s => s.Find(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(issues.ToList());
        }

        [Test]
        public void should_throw_when_multiple_regular_issues_are_found_and_not_part_provided()
        {
            GivenIssues(CreateIssue(1, 1), CreateIssue(2, 1));

            Assert.Throws<InvalidOperationException>(() => Subject.FindIssue(SERIES_ID, AIR_DATE, null));
        }

        [Test]
        public void should_return_null_when_finds_no_issue()
        {
            GivenIssues();

            Subject.FindIssue(SERIES_ID, AIR_DATE, null).Should().BeNull();
        }

        [Test]
        public void should_get_issue_when_single_issue_exists_for_air_date()
        {
            GivenIssues(CreateIssue(1, 1));

            Subject.FindIssue(SERIES_ID, AIR_DATE, null).Should().NotBeNull();
        }

        [Test]
        public void should_get_issue_when_regular_issue_and_special_share_the_same_air_date()
        {
            GivenIssues(CreateIssue(1, 1), CreateIssue(0, 1));

            Subject.FindIssue(SERIES_ID, AIR_DATE, null).Should().NotBeNull();
        }

        [Test]
        public void should_get_special_when_its_the_only_issue_for_the_date_provided()
        {
            GivenIssues(CreateIssue(0, 1));

            Subject.FindIssue(SERIES_ID, AIR_DATE, null).Should().NotBeNull();
        }

        [Test]
        public void should_get_issue_when_two_regular_issues_share_the_same_air_date_and_part_is_provided()
        {
            var issue1 = CreateIssue(1, 1);
            var issue2 = CreateIssue(1, 2);

            GivenIssues(issue1, issue2);

            Subject.FindIssue(SERIES_ID, AIR_DATE, 1).Should().Be(issue1);
            Subject.FindIssue(SERIES_ID, AIR_DATE, 2).Should().Be(issue2);
        }
    }
}
