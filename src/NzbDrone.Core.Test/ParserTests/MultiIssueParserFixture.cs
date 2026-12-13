using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class MultiIssueParserFixture : CoreTest
    {
        [TestCase("Newspaper.S03E01-06.DUAL.BDRip.XviD.AC3.-HELLYWOOD", "Newspaper", 3, new[] { 1, 2, 3, 4, 5, 6 })]
        [TestCase("Newspaper.Title.103.104.720p.HDTV.X264-DIMENSION", "Newspaper Title", 1, new[] { 3, 4 })]
        [TestCase("Newspaper.S03E01.S03E02.720p.HDTV.X264-DIMENSION", "Newspaper", 3, new[] { 1, 2 })]
        [TestCase("The Newspaper S01e01 e02 ShoHD On Demand 1080i DD5 1 ALANiS", "The Newspaper", 1, new[] { 1, 2 })]
        [TestCase("Newspaper.Title.2x04.2x05.720p.BluRay-FUTV", "Newspaper Title", 2, new[] { 4, 5 })]
        [TestCase("Newspaper.Title.S07E22E23.720p.HDTV.X264-DIMENSION", "Newspaper Title", 7, new[] { 22, 23 })]
        [TestCase("Newspaper Title - S07E22 - S07E23 - And Lots of Security.. [HDTV-720p].mkv", "Newspaper Title", 7, new[] { 22, 23 })]
        [TestCase("S03E01.S03E02.720p.HDTV.X264-DIMENSION", "", 3, new[] { 1, 2 })]
        [TestCase("2x04x05.720p.BluRay-FUTV", "", 2, new[] { 4, 5 })]
        [TestCase("S02E04E05.720p.BluRay-FUTV", "", 2, new[] { 4, 5 })]
        [TestCase("S02E03-04-05.720p.BluRay-FUTV", "", 2, new[] { 3, 4, 5 })]
        [TestCase("Newspaper.Kings.S02E09-E10.HDTV.x264-ASAP", "Newspaper Kings", 2, new[] { 9, 10 })]
        [TestCase("Newspaper Kings - 2x9-2x10 - Served Code [SDTV] ", "Newspaper Kings", 2, new[] { 9, 10 })]
        [TestCase("Newspaper Kings - 2x09-2x10 - Served Code [SDTV] ", "Newspaper Kings", 2, new[] { 9, 10 })]
        [TestCase("Hell on Newspaper S02E09 E10 HDTV x264 EVOLVE", "Hell on Newspaper", 2, new[] { 9, 10 })]
        [TestCase("Hell.on.Newspaper.S02E09-E10.720p.HDTV.x264-EVOLVE", "Hell on Newspaper", 2, new[] { 9, 10 })]
        [TestCase("Newspaper's Newsarr - 8x01_02 - Free Falling", "Newspaper's Newsarr", 8, new[] { 1, 2 })]
        [TestCase("8x01_02 - Free Falling", "", 8, new[] { 1, 2 })]
        [TestCase("Newspaper.S01E91-E100", "Newspaper", 1, new[] { 91, 92, 93, 94, 95, 96, 97, 98, 99, 100 })]
        [TestCase("Newspaper.S29E161-E165.PDTV.x264-FQM", "Newspaper", 29, new[] { 161, 162, 163, 164, 165 })]
        [TestCase("Shortland.Newspaper.S22E5363-E5366.HDTV.x264-FiHTV", "Shortland Newspaper", 22, new[] { 5363, 5364, 5365, 5366 })]
        [TestCase("the.Newspaper.101.102.hdtv-lol", "the Newspaper", 1, new[] { 1, 2 })]
        [TestCase("Newspaper.10708.hdtv-lol.mp4", "Newspaper", 1, new[] { 7, 8 })]
        [TestCase("Newspaper.10910.hdtv-lol.mp4", "Newspaper", 1, new[] { 9, 10 })]
        [TestCase("E.010910.HDTVx264REPACKLOL.mp4", "E", 1, new[] { 9, 10 })]
        [TestCase("World Newspaper of Newsarr - 2010x15 - 2010x16 - HD TV.mkv", "World Newspaper of Newsarr", 2010, new[] { 15, 16 })]
        [TestCase("The Newspaper US S01E01-E02 720p HDTV x264", "The Newspaper US", 1, new[] { 1, 2 })]
        [TestCase("Newspaper Title Season 01 Issue 05-06 720p", "Newspaper Title", 1, new[] { 5, 6 })]

        // [TestCase("My Name Is Newsarr - S03E01-E02 - My Name Is Code 28301-016 [SDTV]", "My Name Is Newsarr", 3, new[] { 1, 2 })]
        // [TestCase("Adventure Newspaper - 5x01 - x02 - Dev the Human (2) & Newsarr the Robot (3)", "Adventure Newspaper", 5, new [] { 1, 2 })]
        [TestCase("The Newspaper And The Code - S42 Ep10718 - Ep10722", "The Newspaper And The Code", 42, new[] { 10718, 10719, 10720, 10721, 10722 })]
        [TestCase("The Newspaper And The Code - S42 Ep10688 - Ep10692", "The Newspaper And The Code", 42, new[] { 10688, 10689, 10690, 10691, 10692 })]
        [TestCase("Newspaper.S01E02E03.1080p.BluRay.x264-DeBTViD", "Newspaper", 1, new[] { 2, 3 })]
        [TestCase("grp-zoos01e11e12-1080p", "grp-zoo", 1, new[] { 11, 12 })]
        [TestCase("grp-zoo-s01e11e12-1080p", "grp-zoo", 1, new[] { 11, 12 })]
        [TestCase("Newspaper Title.S6.E1.E2.Issue Name.1080p.WEB-DL", "Newspaper Title", 6, new[] { 1, 2 })]
        [TestCase("Newspaper Title.S6E1-E2.Issue Name.1080p.WEB-DL", "Newspaper Title", 6, new[] { 1, 2 })]
        [TestCase("Newspaper Title.S6E1-S6E2.Issue Name.1080p.WEB-DL", "Newspaper Title", 6, new[] { 1, 2 })]
        [TestCase("Newspaper Title.S6E1E2.Issue Name.1080p.WEB-DL", "Newspaper Title", 6, new[] { 1, 2 })]
        [TestCase("Newspaper Title.S6E1-E2-E3.Issue Name.1080p.WEB-DL", "Newspaper Title", 6, new[] { 1, 2, 3 })]
        [TestCase("Newspaper Title.S6.E1E3.Issue Name.1080p.WEB-DL", "Newspaper Title", 6, new[] { 1, 2, 3 })]
        [TestCase("Newspaper Title.S6.E1-E2.Issue Name.1080p.WEB-DL", "Newspaper Title", 6, new[] { 1, 2 })]
        [TestCase("Newspaper Title.S6.E1-S6E2.Issue Name.1080p.WEB-DL", "Newspaper Title", 6, new[] { 1, 2 })]
        [TestCase("Newspaper Title.S6.E1E2.Issue Name.1080p.WEB-DL", "Newspaper Title", 6, new[] { 1, 2 })]
        [TestCase("Newspaper Title.S6.E1-E2-E3.Issue Name.1080p.WEB-DL", "Newspaper Title", 6, new[] { 1, 2, 3 })]
        [TestCase("Newspaper.Title.S05E01-E02.720p.5.1Ch.BluRay", "Newspaper Title", 5, new[] { 1, 2 })]
        [TestCase("Newspaper.Title.S05E01-02.720p.5.1Ch.BluRay", "Newspaper Title", 5, new[] { 1, 2 })]
        [TestCase("S01E01-E03 - Issue Title.HDTV-720p", "", 1, new[] { 1, 2, 3 })]
        [TestCase("1x01-x03 - Issue Title.HDTV-720p", "", 1, new[] { 1, 2, 3 })]
        [TestCase("Newspaper.Title.E07-E08.180612.1080p-NEXT", "Newspaper Title", 1, new[] { 7, 8 })]
        [TestCase("Newspaper Title? E11-E12 1080p HDTV AAC H.264-NEXT", "Newspaper Title", 1, new[] { 11, 12 })]
        [TestCase("The Newspaper Title (2010) - [S01E01-02-03] - Issue Title", "The Newspaper Title (2010)", 1, new[] { 1, 2, 3 })]
        [TestCase("[AqusiQ-TorrentS.pl]The.Name.of.the.Newspaper.S01E05-06.PL.2160p-Ralf[shogho]", "The Name of the Newspaper", 1, new[] { 5, 6 })]
        [TestCase("[AgusiQ-TorrentS.pl] The.Name.of.the.Newspaper.S01E05-E06.PL.1080i.Ralf [jans12]", "The Name of the Newspaper", 1, new[] { 5, 6 })]
        [TestCase("The.Name.of.the.Newspaper.S01E05-6.PL.1080p.WEBRip.x264-666", "The Name of the Newspaper", 1, new[] { 5, 6 })]
        [TestCase("Newspaper Title - S15E06-07 - City Sushi HDTV-720p", "Newspaper Title", 15, new[] { 6, 7 })]
        [TestCase("Newspaper Title - S01E01-02-03 - Issue Title HDTV-720p", "Newspaper Title", 1, new[] { 1, 2, 3 })]
        [TestCase("Newspaper Title - [02x01x02] - Issue 1", "Newspaper Title", 2, new[] { 1, 2 })]
        [TestCase("Newspaper Title - [02x01-x02] - Issue 1", "Newspaper Title", 2, new[] { 1, 2 })]
        [TestCase("Newspaper Title - [02x01-02] - Issue 1", "Newspaper Title", 2, new[] { 1, 2 })]
        [TestCase("Newspaper Title (2011) - S01E23-E24 - ...E i nuovi orizzonti [HDTV 360p] [ITA].mkv", "Newspaper Title (2011)", 1, new[] { 23, 24 })]
        [TestCase("The Newspaper Title! - S01E01-02-03", "The Newspaper Title!", 1, new[] { 1, 2, 3 })]
        [TestCase("Newspaper Title! (2013) - S04E44-E45 - Il 200 spettacolare episodio da narcisisti!", "Newspaper Title! (2013)", 4, new[] { 44, 45 })]
        [TestCase("Newspaper Title! (2013) - S04E44-E45 - Il 200 spettacolare episodio da narcisisti! [NetflixHD 720p HEVC] [ITA+ENG].mkv", "Newspaper Title! (2013)", 4, new[] { 44, 45 })]
        [TestCase("13 Newspaper Se.1 afl.2-3-4 [VTM]", "13 Newspaper", 1, new[] { 2, 3, 4 })]
        [TestCase("Newspaper T Se.3 afl.3 en 4", "Newspaper T", 3, new[] { 3, 4 })]
        [TestCase("Newspaper Title (S15E06-08) City Sushi", "Newspaper Title", 15, new[] { 6, 7, 8 })]
        [TestCase("Newspaper Title (S05E06-08 of 24) City Sushi", "Newspaper Title", 5, new[] { 6, 7, 8 })]
        [TestCase("Newspaper Title (S05E06-08_of_24) City Sushi", "Newspaper Title", 5, new[] { 6, 7, 8 })]
        [TestCase("Newspaper Title (S5E6-8.of.24) City Sushi", "Newspaper Title", 5, new[] { 6, 7, 8 })]
        [TestCase("Newspaper Title (S5E6-8.of.XX) City Sushi", "Newspaper Title", 5, new[] { 6, 7, 8 })]
        [TestCase("Босх: Спадок (S2E1-4) / Newspaper: Legacy (S2E1-4) (2023) WEB-DL 1080p Ukr/Eng | sub Eng", "Newspaper: Legacy", 2, new[] { 1, 2, 3, 4 })]
        [TestCase("Босх: Спадок / Newspaper: Legacy / S2E1-4 of 10 (2023) WEB-DL 1080p Ukr/Eng | sub Eng", "Newspaper: Legacy", 2, new[] { 1, 2, 3, 4 })]
        [TestCase("Newspaper Title - S26E96-97-98-99-100 - Issue 5931 + Issue 5932 + Issue 5933 + Issue 5934 + Issue 5935", "Newspaper Title", 26, new[] { 96, 97, 98, 99, 100 })]
        [TestCase("Newspaper falls - Temporada 1 [HDTV][Cap.111_120]", "Newspaper falls", 1, new[] { 11, 12, 13, 14, 15, 16, 17, 18, 19, 20 })]
        [TestCase("Newspaper.S101E01-E02.Some.Title.Name.1080p.WEB-DL.AAC2.0.H.264-Release", "Newspaper", 101, new[] { 1, 2 })]
        [TestCase("Newspaper.2006.S101E01-E02.Some.Title.Name.1080p.WEB-DL.AAC2.0.H.264-Release", "Newspaper 2006", 101, new[] { 1, 2 })]
        [TestCase("[AL] Newspaper.Title.S04E17-28.Part.2.German.DL.DTS.1080p.BluRay.x264-Pudding.GerSub-sama", "Newspaper Title", 4, new[] { 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28 })]
        [TestCase("[AL] Newspaper.Title.S04E01-16.German.DL.DTS.1080p.BluRay.x264-Pudding.GerSub-sama", "Newspaper Title", 4, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 })]

        // [TestCase("", "", , new [] {  })]
        public void should_parse_multiple_issues(string postTitle, string title, int season, int[] issues)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeasonNumbers.Should().Equal(season);
            result.IssueNumbers.Should().BeEquivalentTo(issues);
            result.NewspaperTitle.Should().Be(title);
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeFalse();
        }
    }
}
