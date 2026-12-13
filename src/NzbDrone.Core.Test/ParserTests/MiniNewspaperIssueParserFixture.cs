using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class MiniNewspaperIssueParserFixture : CoreTest
    {
        [TestCase("The.Big.Newspaper.Leader.Part.2.DSR.XviD-SYS", "The Big Newspaper Leader", 2)]
        [TestCase("kill-roy-was-here-e07-720p", "kill-roy-was-here", 7)]
        [TestCase("Newspaper and Show 2012 Part 1 REPACK 720p HDTV x264 2HD", "Newspaper and Show 2012", 1)]
        [TestCase("Newspaper Show.2016.E04.Power.720p.WEB-DL.DD5.1.H.264-MARS", "Newspaper Show 2016", 4)]

        // [TestCase("Killroy.Jumped.And.Was.Here.EP02.Issue.Title.DVDRiP.XviD-DEiTY", "Killroy.Jumped.And.Was.Here", 2)]
        // [TestCase("", "", 0)]
        public void should_parse_mini_newspaper_issue(string postTitle, string title, int issueNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.IssueNumbers.Should().HaveCount(1);
            result.SeasonNumbers.Should().Equal(1);
            result.IssueNumbers.First().Should().Be(issueNumber);
            result.NewspaperTitle.Should().Be(title);
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeFalse();
        }

        [TestCase("It's a Newspaper Title.E56.190121.720p-NEXT.mp4", "It's a Newspaper Title", 56, "2019-01-21")]
        [TestCase("My Only Newspaper Title.E37.190120.1080p-NEXT.mp4", "My Only Newspaper Title", 37, "2019-01-20")]
        [TestCase("Newspaper.E191.190121.720p-NEXT.mp4", "Newspaper", 191, "2019-01-21")]
        [TestCase("The Newspaper Title Challenge.E932.190120.720p-NEXT.mp4", "The Newspaper Title Challenge", 932, "2019-01-20")]
        [TestCase("백번의 추억.E12.251019.1080p-F1RST", "백번의 추억", 12, "2025-01-19")]
        [TestCase("나는 SOLO <나는 솔로>.E223.251015.1080p-F1RST", "나는 SOLO 나는 솔로", 223, "2025-10-15")]
        [TestCase("나는 SOLO 그 후, 사랑은 계속된다(나솔사계).E135.251016.1080p-F1RST", "나는 SOLO 그 후, 사랑은 계속된다(나솔사계)", 135, "2025-10-16")]

        // [TestCase("", "", 0, "")]
        public void should_parse_korean_newspaper_issue(string postTitle, string title, int issueNumber, string airdate)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.IssueNumbers.Should().HaveCount(1);
            result.SeasonNumbers.Should().Equal(1);
            result.IssueNumbers.First().Should().Be(issueNumber);
            result.NewspaperTitle.Should().Be(title);
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeFalse();

            // We don't support both SxxExx and airdate yet
            // result.AirDate.Should().Be(airdate);
        }
    }
}
