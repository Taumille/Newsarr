using System.Collections.Generic;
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
    public class FindIssueByTitleFixture : CoreTest<IssueService>
    {
        private List<Issue> _issues;

        [SetUp]
        public void Setup()
        {
            _issues = Builder<Issue>.CreateListOfSize(5)
                                        .Build()
                                        .ToList();
        }

        private void GivenIssuesWithTitles(params string[] titles)
        {
            for (var i = 0; i < titles.Length; i++)
            {
                _issues[i].Title = titles[i];
            }

            Mocker.GetMock<IIssueRepository>()
                  .Setup(s => s.GetIssues(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(_issues);
        }

        [Test]
        public void should_find_issue_by_title()
        {
            const string expectedTitle = "A Journey to the Highlands";
            GivenIssuesWithTitles(expectedTitle);

            Subject.FindIssueByTitle(1, 1, "Downton.Abbey.A.Journey.To.The.Highlands.720p.BluRay.x264-aAF")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [Test]
        public void should_prefer_longer_match()
        {
            const string expectedTitle = "Inside The Walking Dead: Walker University";
            GivenIssuesWithTitles("Inside The Walking Dead", expectedTitle);

            Subject.FindIssueByTitle(1, 1, "The.Walking.Dead.S04.Special.Inside.The.Walking.Dead.Walker.University.720p.HDTV.x264-W4F")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [Test]
        public void should_return_null_when_no_match_is_found()
        {
            GivenIssuesWithTitles();

            Subject.FindIssueByTitle(1, 1, "The.Walking.Dead.S04.Special.Inside.The.Walking.Dead.Walker.University.720p.HDTV.x264-W4F")
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_handle_e00_specials()
        {
            const string expectedTitle = "Inside The Walking Dead: Walker University";
            GivenIssuesWithTitles("Inside The Walking Dead", expectedTitle, "Inside The Walking Dead Walker University 2");

            Subject.FindIssueByTitle(1, 1, "The.Walking.Dead.S04E00.Inside.The.Walking.Dead.Walker.University.720p.HDTV.x264-W4F")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [TestCase("Dead.Man.Walking.S04E00.Inside.The.Walking.Dead.Walker.University.720p.HDTV.x264-W4F", "Inside The Walking Dead: Walker University", new[] { "Inside The Walking Dead", "Inside The Walking Dead Walker University 2" })]
        [TestCase("Who.1999.S11E00.Twice.Upon.A.Time.1080p.AMZN.WEB-DL.DDP5.1.H.264-NTb", "Twice Upon A Time", new[] { "Last Christmas" })]
        [TestCase("Who.1999.S11E00.Twice.Upon.A.Time.Christmas.Special.720p.HDTV.x264-FoV", "Twice Upon A Time", new[] { "Last Christmas" })]
        [TestCase("Who.1999.S10E00.Christmas.Special.The.Return.Of.Doctor.Mysterio.1080p.BluRay.x264-OUIJA", "The Return Of Doctor Mysterio", new[] { "Doctor Mysterio" })]
        public void should_handle_special(string releaseTitle, string expectedTitle, string[] rejectedTitles)
        {
            GivenIssuesWithTitles(rejectedTitles.Concat(new[] { expectedTitle }).ToArray());

            var issue = Subject.FindIssueByTitle(1, 0, releaseTitle);

            issue.Should().NotBeNull();
            issue.Title.Should().Be(expectedTitle);
        }

        [Test]
        public void should_handle_special_with_apostrophe_in_title()
        {
            var releaseTitle = "The.Profit.S06E00.An.Inside.Look-Sweet.Petes.720p.HDTV.";
            var title = "An Inside Look- Sweet Petes";

            GivenIssuesWithTitles(title);

            var issue = Subject.FindIssueByTitle(1, 0, releaseTitle);

            issue.Should().NotBeNull();
            issue.Title.Should().Be(title);
        }
    }
}
