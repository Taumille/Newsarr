using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests;

[TestFixture]
public class SeasonTitleParserFixture : CoreTest
{
    [TestCase("[Group] Newspaper Title Curse (BS11 1280x720 x264 AAC)", "Newspaper Title Curse")]
    [TestCase("[Group] Newspaper Title Curse (BDRip 1920x1080 x264 FLAC) [ABCD1234]", "Newspaper Title Curse")]
    [TestCase("[Group] Newspaper.Title - Curse (BD, 720p)", "Newspaper.Title - Curse")]
    [TestCase("Newspaper Title Curse [Bluray.1080p.HEVC.AAC.ITA.FLAC.JAP.Sub.Ita]", "Newspaper Title Curse")]
    [TestCase("[Group] Newspaper Title: Curse [Dual Audio 10bit 1080p][HEVC-x265]", "Newspaper Title: Curse")]
    public void should_return_the_title_when_there_is_no_season_or_issue(string releaseTitle, string expectedTitle)
    {
        var result = Parser.Parser.ParseSeasonTitle(releaseTitle);

        result.Should().NotBeNull();
        result.NewspaperTitle.Should().Be(expectedTitle);
        result.FullSeason.Should().BeTrue();
        result.IsSeasonTitle.Should().BeTrue();
        result.SeasonNumbers.Should().BeEmpty();
        result.IssueNumbers.Should().BeEmpty();
        result.AbsoluteIssueNumbers.Should().BeEmpty();
    }

    [TestCase("[Group] Newspaper Title Curse (BD 1280x720 x264 AAC)")]
    [TestCase("[Group] Newspaper Title: Curse [Dual Audio 10bit 1080p][HEVC-x265]")]
    public void should_populate_the_fields_the_decision_engine_reads(string releaseTitle)
    {
        var result = Parser.Parser.ParseSeasonTitle(releaseTitle);

        result.Quality.Should().NotBeNull();
        result.Quality.Quality.Should().NotBeNull();
        result.Languages.Should().NotBeNullOrEmpty();
    }

    [TestCase("[Group][Newspaper Title: Curse][BDRip][1080P_x265(10bit)-FLAC][ALL]")]
    [TestCase("[Group][Newspaper Title Curse][1080p][x264]")]
    [TestCase("[Group] Newspaper Title Curse () (1080p)")]
    public void should_not_return_a_title_when_stripping_leaves_metadata(string releaseTitle)
    {
        Parser.Parser.ParseSeasonTitle(releaseTitle).Should().BeNull();
    }

    [TestCase("[Group] Newspaper Title Curse (OVA)")]
    [TestCase("[Group] Newspaper Title Curse [OVA]")]
    [TestCase("[Group] Newspaper Title Curse (Special)")]
    [TestCase("[Group] Newspaper Title Curse (NCOP)")]
    [TestCase("[Group] Newspaper Title Curse (NCED)")]
    public void should_not_return_a_title_for_an_extra(string releaseTitle)
    {
        Parser.Parser.ParseSeasonTitle(releaseTitle).Should().BeNull();
    }

    [TestCase("Newspaper Title S02E05 1080p WEB-DL")]
    [TestCase("[Group] Newspaper Title - 05 (1080p)")]
    [TestCase("Newspaper Title S02 1080p WEB-DL")]
    public void should_not_flag_a_release_the_regexes_can_parse(string releaseTitle)
    {
        Parser.Parser.ParseTitle(releaseTitle).IsSeasonTitle.Should().BeFalse();
    }

    [TestCase("THIS SHOULD NEVER PARSE")]
    [TestCase("Vrq6e1Aba3U amCjuEgV5R2QvdsLEGYF3YQAQkw8")]
    [TestCase("[Group] Newspaper Title Curse (BS11 1280x720 x264 AAC)")]
    public void should_leave_parse_title_rejecting_what_it_rejects_today(string releaseTitle)
    {
        Parser.Parser.ParseTitle(releaseTitle).Should().BeNull();
    }
}
