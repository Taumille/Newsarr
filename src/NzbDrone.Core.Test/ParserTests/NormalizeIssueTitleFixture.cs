using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class NormalizeIssueTitleFixture : CoreTest
    {
        [TestCase("Issue Title", "issue title")]
        [TestCase("A.B,C;", "a b c")]
        [TestCase("Issue  Title", "issue title")]
        [TestCase("French Title (1)", "french title")]
        [TestCase("Newspaper.Title.S01.Special.Issue.Title.720p.HDTV.x264-Newsarr", "issue title")]
        [TestCase("Newspaper.Title.S01E00.Issue.Title.720p.HDTV.x264-Newsarr", "issue title")]
        public void should_normalize_issue_title(string input, string expected)
        {
            var result = Parser.Parser.NormalizeIssueTitle(input);

            result.Should().Be(expected);
        }
    }
}
