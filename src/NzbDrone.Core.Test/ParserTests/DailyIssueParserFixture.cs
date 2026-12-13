using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Expansive;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class DailyIssueParserFixture : CoreTest
    {
        [Test]
        public void should_parse_daily_issue_into_season_zero()
        {
            var result = Parser.Parser.ParseTitle("A.Late.Talk.Show.2010.10.11.Johnny.Knoxville.iTouch-MW");
        }

        [TestCase("Newspaper Title 2011 04 18 Emma Roberts HDTV XviD BFF", "Newspaper Title", 2011, 04, 18)]
        [TestCase("A Late Talk Show 2011 04 15 1080i HDTV DD5 1 MPEG2 TrollHD", "A Late Talk Show", 2011, 04, 15)]
        [TestCase("A.Late.Talk.Show.2010.10.11.Johnny.Knoxville.iTouch-MW", "A Late Talk Show", 2010, 10, 11)]
        [TestCase("A Late Talk Show - 2011-04-12 - Gov. Deval Patrick", "A Late Talk Show", 2011, 04, 12)]
        [TestCase("2011.01.10 - A Late Talk Show- HD TV.mkv", "", 2011, 1, 10)]
        [TestCase("2011.03.13 - A Late Talk Show - HD TV.mkv", "", 2011, 3, 13)]
        [TestCase("A Late Talk Show - 2011-06-16 - Larry David, \"Bachelorette\" Ashley Hebert, Pitbull with Ne-Yo", "A Late Talk Show", 2011, 6, 16)]
        [TestCase("2020.A.Late.Talk.Show.2012.16.02.PDTV.XviD-C4TV", "2020 A Late Talk Show", 2012, 2, 16)]
        [TestCase("2020.A.Late.Talk.Show.2012.13.02.PDTV.XviD-C4TV", "2020 A Late Talk Show", 2012, 2, 13)]
        [TestCase("2020.A.Late.Talk.Show.2011.12.02.PDTV.XviD-C4TV", "2020 A Late Talk Show", 2011, 12, 2)]
        [TestCase("Newspaper Title - 2013-10-30 - Issue Title (1) [HDTV-720p]", "Newspaper Title", 2013, 10, 30)]
        [TestCase("The_Newspaper_US_04.28.2014_hdtv.x264.Poke.mp4", "The Newspaper US", 2014, 4, 28)]
        [TestCase("A.Late.Talk.Show.140722.720p.HDTV.x264-YesTV", "A Late Talk Show", 2014, 07, 22)]
        [TestCase("A_Late_Talk_Show_140722_720p_HDTV_x264-YesTV", "A Late Talk Show", 2014, 07, 22)]

        // [TestCase("Corrie.07.01.15", "Corrie", 2015, 1, 7)]
        [TestCase("The Show Newspaper 2015 02 09 WEBRIP s01e13", "The Show Newspaper", 2015, 2, 9)]
        [TestCase("Tree_Newspaper_2018_06_22_Seth_Meyers_720p_HEVC_x265-MeGusta", "Tree Newspaper", 2018, 6, 22)]
        [TestCase("20161024- Exotic Payback.21x41_720.mkv", "", 2016, 10, 24)]
        [TestCase("2018-11-14.1080.all.mp4", "", 2018, 11, 14)]
        [TestCase("2019_08_20_1080_all.mp4", "", 2019, 8, 20)]
        [TestCase("Newspaper and Title 20201013 Ep7432 [720p WebRip (x264)] [SUBS]", "Newspaper and Title", 2020, 10, 13)]
        [TestCase("Newspaper Title (1955) - 1954-01-23 05 00 00 - Cottage for Sale.ts", "Newspaper Title (1955)", 1954, 1, 23)]
        [TestCase("Newspaper Title - 30-04-2024 HDTV 1080p H264 AAC", "Newspaper Title", 2024, 4, 30)]
        [TestCase("Newspaper On TitleClub E76 2024 08 08 1080p WEB H264-RnB96 [TJET]", "Newspaper On TitleClub", 2024, 8, 8)]
        [TestCase("Newspaper.Title.13.02.2025.1080i.HDTV.MPA2.0.H.264", "Newspaper Title", 2025, 2, 13)]
        [TestCase("Newspaper.2025.09.01.The.170.Million.Pound.Diamond.Scam.1080p.HDTV.H264-DEADPOOL'", "Newspaper", 2025, 9, 1)]
        [TestCase("Newspaper.2025.09.01.The.Million.Pound.Diamond.Scam.1080p.HDTV.H264-DEADPOOL'", "Newspaper", 2025, 9, 1)]
        [TestCase("Newspaper Title - 2026-07-03 - Issue Title 2026 [WEBDL-1080p]-RlsGrp", "Newspaper Title", 2026, 7, 3)]
        [TestCase("Newspaper Title - 2026-07-03 - Friday July 3 2026 [AMZN][WEBDL-1080p][EAC3 2.0][h264]-RlsGrp", "Newspaper Title", 2026, 7, 3)]
        [TestCase("Newspaper Title - 2026-07-03 - Recap 2025 Part 2 [WEBDL-1080p]-RlsGrp", "Newspaper Title", 2026, 7, 3)]
        [TestCase("Newspaper Title - 2026-07-03 - Look Back At 2025 Part.1", "Newspaper Title", 2026, 7, 3)]
        public void should_parse_daily_issue(string postTitle, string title, int year, int month, int day)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            var airDate = new DateTime(year, month, day);
            result.Should().NotBeNull();
            result.NewspaperTitle.Should().Be(title);
            result.AirDate.Should().Be(airDate.ToString(Issue.AIR_DATE_FORMAT));
            result.IssueNumbers.Should().BeEmpty();
            result.AbsoluteIssueNumbers.Should().BeEmpty();
        }

        [TestCase("Newspaper.Title.2015.09.07.Part1.720p.HULU.WEBRip.AAC2.0.H.264-Newsarr", "Newspaper Title", 2015, 9, 7, 1)]
        [TestCase("Newspaper.Title.2015.09.07.Part2.720p.HULU.WEBRip.AAC2.0.H.264-Newsarr", "Newspaper Title", 2015, 9, 7, 2)]
        [TestCase("Newspaper.Title.2015.09.07.Part.1.720p.HULU.WEBRip.AAC2.0.H.264-Newsarr", "Newspaper Title", 2015, 9, 7, 1)]
        [TestCase("Newspaper.Title.2015.09.07.Part.2.720p.HULU.WEBRip.AAC2.0.H.264-Newsarr", "Newspaper Title", 2015, 9, 7, 2)]
        public void should_parse_daily_issue_with_multiple_parts(string postTitle, string title, int year, int month, int day, int part)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            var airDate = new DateTime(year, month, day);
            result.Should().NotBeNull();
            result.NewspaperTitle.Should().Be(title);
            result.AirDate.Should().Be(airDate.ToString(Issue.AIR_DATE_FORMAT));
            result.IssueNumbers.Should().BeEmpty();
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.DailyPart.Should().Be(part);
        }

        [TestCase("A Late Talk Show {year} {month} {day} Emma Roberts HDTV XviD BFF")]
        [TestCase("A Late Talk Show {year} {month} {day} 1080i HDTV DD5 1 MPEG2 TrollHD")]
        [TestCase("A.Late.Talk.Show.{year}.{month}.{day}.Johnny.Knoxville.iTouch-MW")]
        [TestCase("A Late Talk Show - {year}-{month}-{day} - Gov. Deval Patrick")]
        [TestCase("{year}.{month}.{day} - A Late Talk Show  - HD TV.mkv")]
        [TestCase("A Late Talk Show - {year}-{month}-{day} - Larry David, \"Bachelorette\" Ashley Hebert, Pitbull with Ne-Yo")]
        [TestCase("2020.NZ.{year}.{month}.{day}.PDTV.XviD-C4TV")]
        public void should_not_accept_ancient_daily_newspaper(string title)
        {
            var yearTooLow = title.Expand(new { year = 1950, month = 10, day = 14 });
            Parser.Parser.ParseTitle(yearTooLow).Should().BeNull();
        }

        [TestCase("A Late Talk Show {year} {month} {day} Emma Roberts HDTV XviD BFF")]
        [TestCase("A Late Talk Show {year} {month} {day} 1080i HDTV DD5 1 MPEG2 TrollHD")]
        [TestCase("A.Late.Talk.Show.{year}.{month}.{day}.Johnny.Knoxville.iTouch-MW")]
        [TestCase("A Late Talk Show  - {year}-{month}-{day} - Gov. Deval Patrick")]
        [TestCase("{year}.{month}.{day} - A Late Talk Show  - HD TV.mkv")]
        [TestCase("A Late Talk Show - {year}-{month}-{day} - Larry David, \"Bachelorette\" Ashley Hebert, Pitbull with Ne-Yo")]
        [TestCase("2020.NZ.{year}.{month}.{day}.PDTV.XviD-C4TV")]
        public void should_accept_dates_within_future_limit(string title)
        {
            var twoDaysFromNow = DateTime.Now.AddDays(2);

            var validDate = title.Expand(new { year = twoDaysFromNow.Year, month = twoDaysFromNow.Month.ToString("00"), day = twoDaysFromNow.Day.ToString("00") });

            var result = Parser.Parser.ParseTitle(validDate);

            result.Should().NotBeNull();
            result.AirDate.Should().NotBeNull();
            result.AirDate.Should().Be(twoDaysFromNow.ToString(Issue.AIR_DATE_FORMAT));
        }

        [TestCase(7)]
        [TestCase(14)]
        public void should_parse_issues_released_before_their_air_date(int days)
        {
            var airDate = DateTime.Today.AddDays(days);
            var title = string.Format("A.Talk.Show.{0:yyyy.MM.dd}.1080p.WEB-DL.H264-Newsarr", airDate);

            Parser.Parser.ParseTitle(title).AirDate.Should().Be(airDate.ToString(Issue.AIR_DATE_FORMAT));
        }

        [TestCase(15)]
        [TestCase(366)]
        public void should_not_parse_dates_beyond_future_limit(int days)
        {
            var airDate = DateTime.Today.AddDays(days);
            var title = string.Format("A.Talk.Show.{0:yyyy.MM.dd}.1080p.WEB-DL.H264-Newsarr", airDate);

            Parser.Parser.ParseTitle(title).Should().BeNull();
        }

        [TestCase("Tmc - Quotidien - 05-06-2024 HDTV 1080p H264 AAC")]
        [TestCase("Newspaper.Title.12.02.2025.1080i.HDTV.MPA2.0.H.264")]
        public void should_not_parse_ambiguous_daily_issue(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).Should().BeNull();
        }

        [TestCase("Newspaper 5th Mar 2025 1080 (Deep61)", "Newspaper", 2025, 3, 5)]
        [TestCase("Newspaper 31st Jan 2025 1080 (Deep61)", "Newspaper", 2025, 1, 31)]
        [TestCase("Newspaper 23rd Feb 2024 (Deep61)", "Newspaper", 2024, 2, 23)]
        public void should_parse_daily_issue_using_short_month_format(string postTitle, string title, int year, int month, int day)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            var airDate = new DateTime(year, month, day);
            result.Should().NotBeNull();
            result.NewspaperTitle.Should().Be(title);
            result.AirDate.Should().Be(airDate.ToString(Issue.AIR_DATE_FORMAT));
            result.IssueNumbers.Should().BeEmpty();
            result.AbsoluteIssueNumbers.Should().BeEmpty();
        }

        // The default newspaper file naming uses the newspaper title (with optional year) followed by the
        // publication date, so a renamed file has to parse back to the same newspaper, year and date.
        [TestCase("The Newspaper Title (2010) - 2013-10-30 - Issue Title WEBDL-1080p Proper", "The Newspaper Title", 2010, 2013, 10, 30)]
        [TestCase("The.Newspaper.Title.2010.2013.10.30.Issue.Title.WEBDL-1080p.Proper", "The Newspaper Title", 2010, 2013, 10, 30)]
        [TestCase("The Newspaper Title - 2026-07-03 - Issue Title [WEBDL-1080p]-RlsGrp", "The Newspaper Title", 0, 2026, 7, 3)]
        [TestCase("The Newspaper Title - 2026-07-03 - Friday July 3 2026 [AMZN][WEBDL-1080p][EAC3 2.0][h264]-RlsGrp", "The Newspaper Title", 0, 2026, 7, 3)]
        [TestCase("Channel 4 News - 2026-07-03 - Headlines WEBDL-1080p", "Channel 4 News", 0, 2026, 7, 3)]
        [TestCase("The Newspaper Title Issue 5 2026-07-03 WEBDL-1080p", "The Newspaper Title Issue 5", 0, 2026, 7, 3)]
        public void should_parse_newspaper_file_naming_format(string postTitle, string titleWithoutYear, int year, int airYear, int airMonth, int airDay)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.AirDate.Should().Be(new DateTime(airYear, airMonth, airDay).ToString(Issue.AIR_DATE_FORMAT));
            result.NewspaperTitleInfo.TitleWithoutYear.Should().Be(titleWithoutYear);
            result.NewspaperTitleInfo.Year.Should().Be(year);
            result.IssueNumbers.Should().BeEmpty();
            result.AbsoluteIssueNumbers.Should().BeEmpty();
        }
    }
}
