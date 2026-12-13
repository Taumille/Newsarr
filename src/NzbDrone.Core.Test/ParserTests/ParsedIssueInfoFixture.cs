using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ParsedIssueInfoFixture : CoreTest
    {
        [Test]
        public void should_not_be_possible_special_issue_without_a_newspaper_title()
        {
            var parsedIssueInfo = new ParsedIssueInfo { NewspaperTitle = "", IssueNumbers = [7] };

            parsedIssueInfo.IsPossibleSpecialIssue.Should().BeFalse();
        }

        [Test]
        public void should_be_possible_special_issue_for_issue_zero_without_newspaper_title()
        {
            var parsedIssueInfo = new ParsedIssueInfo { NewspaperTitle = "", IssueNumbers = [0] };

            parsedIssueInfo.IsPossibleSpecialIssue.Should().BeTrue();
        }

        [TestCase("Newspaper.Title.S01E01-E02.1080p.BluRay.x264-RlsGrp", ReleaseType.MultiIssue)]
        [TestCase("Newspaper.Title.S01E01.1080p.BluRay.x264-RlsGrp", ReleaseType.SingleIssue)]
        public void should_get_release_type(string title, ReleaseType expected)
        {
            Parser.Parser.ParseTitle(title).ReleaseType.Should().Be(expected);
        }

        [Test]
        public void should_format_multi_issue()
        {
            var parsedIssueInfo = new ParsedIssueInfo { NewspaperTitle = "Newspaper Title", IssueNumbers = [5, 6] };

            parsedIssueInfo.ToString().Should().Contain("E05-06");
        }
    }
}
