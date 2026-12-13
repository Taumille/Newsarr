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
                                        SeasonNumbers = [1],
                                        NewspaperTitle = ""
                                    };

            parsedIssueInfo.IsPossibleSpecialIssue.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_issue_numbers_is_empty()
        {
            var parsedIssueInfo = new ParsedIssueInfo
            {
                SeasonNumbers = [1],
                NewspaperTitle = ""
            };

            parsedIssueInfo.IsPossibleSpecialIssue.Should().BeTrue();
        }

        [TestCase("Title.the.Newspaper.S02.Special-Inside.Chesters.Mill.HDTV.x264-BAJSKORV")]
        [TestCase("Title.the.Newspaper.S02.Special-Inside.Chesters.Mill.720p.HDTV.x264-BAJSKORV")]
        [TestCase("Title.the.Newspaper.S05.Special.HDTV.x264-2HD")]
        public void IsPossibleSpecialIssue_should_be_true(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialIssue.Should().BeTrue();
        }

        [TestCase("Title.the.Newspaper.S11E00.A.Christmas.Carol.Special.720p.HDTV-FieldOfView")]
        public void IsPossibleSpecialIssue_should_be_true_if_e00_special(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialIssue.Should().BeTrue();
        }

        [TestCase("Big.Special.Show.S05.HDTV.x264-2HD")]
        public void IsPossibleSpecialIssue_should_be_false_for_Special_in_title(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialIssue.Should().BeFalse();
        }
    }
}
