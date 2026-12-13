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
        public void should_be_possible_scene_season_special_for_e00_in_a_regular_season()
        {
            var parsedIssueInfo = new ParsedIssueInfo { SeasonNumbers = [2], IssueNumbers = [0] };

            parsedIssueInfo.IsPossibleSceneSeasonSpecial.Should().BeTrue();
        }

        [Test]
        public void should_not_be_possible_scene_season_special_in_season_zero()
        {
            var parsedIssueInfo = new ParsedIssueInfo { SeasonNumbers = [0], IssueNumbers = [0] };

            parsedIssueInfo.IsPossibleSceneSeasonSpecial.Should().BeFalse();
        }

        [Test]
        public void should_not_be_possible_scene_season_special_without_a_season()
        {
            var parsedIssueInfo = new ParsedIssueInfo { SeasonNumbers = [], IssueNumbers = [0] };

            parsedIssueInfo.IsPossibleSceneSeasonSpecial.Should().BeFalse();
        }

        [Test]
        public void should_not_be_possible_special_issue_without_a_season_or_newspaper_title()
        {
            var parsedIssueInfo = new ParsedIssueInfo { NewspaperTitle = "", SeasonNumbers = [], IssueNumbers = [7] };

            parsedIssueInfo.IsPossibleSpecialIssue.Should().BeFalse();
        }

        [Test]
        public void should_be_possible_special_issue_in_season_zero_without_newspaper_title()
        {
            var parsedIssueInfo = new ParsedIssueInfo { NewspaperTitle = "", SeasonNumbers = [0], IssueNumbers = [7] };

            parsedIssueInfo.IsPossibleSpecialIssue.Should().BeTrue();
        }

        [TestCase(new[] { 1, 2, 3 }, "Seasons 01-03")]
        [TestCase(new[] { 1, 3, 5 }, "Seasons 01, 03, 05")]
        [TestCase(new[] { 2 }, "Season 02")]
        [TestCase(new int[0], "[Unknown Season]")]
        public void should_format_full_season(int[] seasonNumbers, string expected)
        {
            var parsedIssueInfo = new ParsedIssueInfo { NewspaperTitle = "Newspaper Title", SeasonNumbers = [.. seasonNumbers], FullSeason = true };

            parsedIssueInfo.ToString().Should().Contain(expected);
        }

        [TestCase("Newspaper.Title.S01-S03.1080p.BluRay.x264-RlsGrp", ReleaseType.MultiSeasonPack)]
        [TestCase("Newspaper.Title.S01.1080p.BluRay.x264-RlsGrp", ReleaseType.SeasonPack)]
        [TestCase("Newspaper.Title.S01E01-E02.1080p.BluRay.x264-RlsGrp", ReleaseType.MultiIssue)]
        [TestCase("Newspaper.Title.S01E01.1080p.BluRay.x264-RlsGrp", ReleaseType.SingleIssue)]
        public void should_get_release_type(string title, ReleaseType expected)
        {
            Parser.Parser.ParseTitle(title).ReleaseType.Should().Be(expected);
        }

        [Test]
        public void should_format_issue_with_first_season()
        {
            var parsedIssueInfo = new ParsedIssueInfo { NewspaperTitle = "Newspaper Title", SeasonNumbers = [2], IssueNumbers = [5, 6] };

            parsedIssueInfo.ToString().Should().Contain("S02E05-06");
        }
    }
}
