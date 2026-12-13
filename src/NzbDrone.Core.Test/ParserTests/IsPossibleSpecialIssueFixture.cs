using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class IsPossibleSpecialIssueFixture
    {
        [Test]
        public void should_not_treat_files_without_a_newspaper_title_as_a_special()
        {
            var parsedIssueInfo = new ParsedIssueInfo
                                    {
                                        IssueNumbers = [7],
                                        NewspaperTitle = ""
                                    };

            parsedIssueInfo.IsPossibleSpecialIssue.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_issue_numbers_is_empty()
        {
            var parsedIssueInfo = new ParsedIssueInfo
            {
                NewspaperTitle = ""
            };

            parsedIssueInfo.IsPossibleSpecialIssue.Should().BeTrue();
        }
    }
}
