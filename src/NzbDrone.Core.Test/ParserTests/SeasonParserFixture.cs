using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SeasonParserFixture : CoreTest
    {
        [TestCase("30.Newspaper.Season.04.HDTV.XviD-DIMENSION", "30 Newspaper", 4)]
        [TestCase("Newsarr.and.Newspaper.S02.720p.x264-DIMENSION", "Newsarr and Newspaper", 2)]
        [TestCase("The.Newspaper.US.S03.720p.x264-DIMENSION", "The Newspaper US", 3)]
        [TestCase(@"Newspaper.of.Newsarr.S03.720p.BluRay-CLUE\REWARD", "Newspaper of Newsarr", 3)]
        [TestCase("Newspaper Time S02 720p HDTV x264 CRON", "Newspaper Time", 2)]
        [TestCase("Newspaper.2021.S04.iNTERNAL.DVDRip.XviD-VCDVaULT", "Newspaper 2021", 4)]
        [TestCase("Newspaper Five 0 S01 720p WEB DL DD5 1 H 264 NT", "Newspaper Five 0", 1)]
        [TestCase("30 Newspaper S03 WS PDTV XviD FUtV", "30 Newspaper", 3)]
        [TestCase("The Newspaper Season 4 WS PDTV XviD FUtV", "The Newspaper", 4)]
        [TestCase("Newspaper Season 1 720p WEB DL DD 5 1 h264 TjHD", "Newspaper", 1)]
        [TestCase("The Newspaper Season4 WS PDTV XviD FUtV", "The Newspaper", 4)]
        [TestCase("Newspaper S 01 720p WEB DL DD 5 1 h264 TjHD", "Newspaper", 1)]
        [TestCase("Newspaper Confidential   Season 3", "Newspaper Confidential", 3)]
        [TestCase("Newspaper.S01.720p.WEBDL.DD5.1.H.264-NTb", "Newspaper", 1)]
        [TestCase("Newspaper.Makes.It.Right.S02.720p.HDTV.AAC5.1.x265-NOGRP", "Newspaper Makes It Right", 2)]
        [TestCase("Newspaper Title S01 4K 2160p WEB-DL x265-GRP", "Newspaper Title", 1)]
        [TestCase("Newspaper Title S01 S01 4K 2160p WEB-DL x265-GRP", "Newspaper Title", 1)]
        [TestCase("Newspaper Title S01 2K WEB-DL x265-GRP", "Newspaper Title", 1)]
        [TestCase("Newspaper 10K Title S01 WEB-DL x265-GRP", "Newspaper 10K Title", 1)]
        [TestCase("My.Newspaper.S2014.720p.HDTV.x264-ME", "My Newspaper", 2014)]
        [TestCase("Newspaper.Saison3.VOSTFR.HDTV.XviD-NOTAG", "Newspaper", 3)]
        [TestCase("Newspaper.SAISON.1.VFQ.PDTV.H264-ACC-ROLLED", "Newspaper", 1)]
        [TestCase("Newspaper Title - Newspaper 1 (1970) DivX", "Newspaper Title", 1)]
        [TestCase("NewspaperTitle.S03.540p.AMZN.WEB-DL.DD+2.0.x264-RTN", "NewspaperTitle", 3)]
        [TestCase("Newspaper.Title.S01.576p.BluRay.DD5.1.x264-HiSD", "Newspaper Title", 1)]
        [TestCase("Newspaper.Stagione.3.HDTV.XviD-NOTAG", "Newspaper", 3)]
        [TestCase("Newspaper.Stagione.3.HDTV.XviD-NOTAG", "Newspaper", 3)]
        [TestCase("Newspaper No More S01 2023 1080p WEB-DL AVC AC3 2.0 Dual Audio -ZR-", "Newspaper No More", 1)]
        [TestCase("Newspaper Title / S1E1-8 of 8 [2024, WEB-DL 1080p] + Original + RUS", "Newspaper Title", 1)]
        [TestCase("Newspaper Title / S2E1-16 of 16 [2022, WEB-DL] RUS", "Newspaper Title", 2)]
        [TestCase("[hchcsen] Mobile Newspaper 00 S01 [BD Remux Dual Audio 1080p AVC 2xFLAC] (Kidou Senshi Gundam 00 Season 1)", "Mobile Newspaper 00", 1)]
        [TestCase("[HorribleRips] Mobile Newspaper 00 S1 [1080p]", "Mobile Newspaper 00", 1)]
        [TestCase("[Zoombie] Newspaper 100: Bucket List S01 [Web][MKV][h265 10-bit][1080p][AC3 2.0][Softsubs (Zoombie)]", "Newspaper 100: Bucket List", 1)]
        [TestCase("[GROUP] Newspaper: Title (2023) (Season 1) [BDRip] [1080p Dual Audio HEVC 10 bits DDP] (serie) (Batch)", "Newspaper: Title (2023)", 1)]
        [TestCase("[GROUP] Newspaper: Title (2023) (Season 1) [BDRip] [1080p Dual Audio HEVC 10-bits DDP] (serie) (Batch)", "Newspaper: Title (2023)", 1)]
        [TestCase("[GROUP] Newspaper: Title (2023) (Season 1) [BDRip] [1080p Dual Audio HEVC 10-bit DDP] (serie) (Batch)", "Newspaper: Title (2023)", 1)]
        [TestCase("Newspaperless (2016/S01/WEB-DL/1080p/AC3 5.1/DUAL/SUB)", "Newspaperless (2016)", 1)]
        [TestCase("Newspaper (1994) - Temporada 10", "Newspaper (1994)", 10)]
        [TestCase("Newspaper S01 1080p HMAX WEB-DL DD+ 5.1 H.265", "Newspaper", 1)]
        [TestCase("Newspaper S01 1440p HMAX WEB-DL DD+ 5.1 H.265", "Newspaper", 1)]
        [TestCase("[Judas] Newspaper E (Newspaper J) (Season 04) [1080p][HEVC x265 10bit][Dual-Audio][Multi-Subs] (Batch)", "Newspaper E (Newspaper J)", 4)]
        [TestCase("1234 [Sezon 3] [1080p] [NF] [WEB-DL] [H264] [DDP5.1.Atmos-K83] [Serial Polski]", "1234", 3)]
        [TestCase("1234 [Season 3] [1080p] [NF] [WEB-DL] [H264] [DDP5.1.Atmos-K83] [Serial Polski]", "1234", 3)]
        [TestCase("1234 (2026) (S03) [MULTi] [1080p] [NF] [WEB-DL] [H.264] [DD5.1-RX] [Serial polski]", "1234 (2026)", 3)]
        public void should_parse_full_season_release(string postTitle, string title, int season)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeasonNumbers.Should().Equal(season);
            result.NewspaperTitle.Should().Be(title);
            result.IssueNumbers.Should().BeEmpty();
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeTrue();
        }

        [TestCase("Acropolis Newspaper S05 EXTRAS DVDRip XviD RUNNER", "Acropolis Newspaper", 5)]
        [TestCase("Punky Newspaper S01 EXTRAS DVDRip XviD RUNNER", "Punky Newspaper", 1)]
        [TestCase("Instant Newspaper S03 EXTRAS DVDRip XviD OSiTV", "Instant Newspaper", 3)]
        [TestCase("The.Newspaper.S03.Extras.01.Deleted.Scenes.720p", "The Newspaper", 3)]
        [TestCase("The.Newspaper.S03.Extras.02.720p", "The Newspaper", 3)]
        public void should_parse_season_extras(string postTitle, string title, int season)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeasonNumbers.Should().Equal(season);
            result.NewspaperTitle.Should().Be(title);
            result.IssueNumbers.Should().BeEmpty();
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeTrue();
            result.IsSeasonExtra.Should().BeTrue();
        }

        [TestCase("Newspaper.to.Me.S03.SUBPACK.DVDRip.XviD-REWARD", "Newspaper to Me", 3)]
        [TestCase("The.Newspaper.S02.SUBPACK.DVDRip.XviD-REWARD", "The Newspaper", 2)]
        [TestCase("Newspaper.S11.SUBPACK.DVDRip.XviD-REWARD", "Newspaper", 11)]
        public void should_parse_season_subpack(string postTitle, string title, int season)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeasonNumbers.Should().Equal(season);
            result.NewspaperTitle.Should().Be(title);
            result.IssueNumbers.Should().BeEmpty();
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeTrue();
            result.IsSeasonExtra.Should().BeTrue();
        }

        [TestCase("The.Newspaper.2016.S02.Part.1.1080p.NF.WEBRip.DD5.1.x264-NTb", "The Newspaper 2016", 2, 1)]
        [TestCase("The.Newspaper.S07.Vol.1.1080p.NF.WEBRip.DD5.1.x264-NTb", "The Newspaper", 7, 1)]
        [TestCase("The.Newspaper.S06.P1.1080p.Blu-Ray.10-Bit.Dual-Audio.TrueHD.x265-iAHD", "The Newspaper", 6, 1)]
        [TestCase("[Group] Newspaper Title S03 - Vol.02 [BD 1080p FLAC]", "Newspaper Title", 3, 2)]
        [TestCase("[Group] Newspaper Title S03 Vol.02 [BD 1080p FLAC]", "Newspaper Title", 3, 2)]
        [TestCase("[Group] Newspaper Title S03 Part 2 [1080p]", "Newspaper Title", 3, 2)]
        public void should_parse_partial_season_release(string postTitle, string title, int season, int seasonPart)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeasonNumbers.Should().Equal(season);
            result.NewspaperTitle.Should().Be(title);
            result.IssueNumbers.Should().BeEmpty();
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeFalse();
            result.IsPartialSeason.Should().BeTrue();
            result.SeasonPart.Should().Be(seasonPart);
        }

        [TestCase("The Newspaper S01-05 WS BDRip X264-REWARD-No Rars", "The Newspaper", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Newspaper.Title.S01-S09.1080p.AMZN.WEB-DL.DDP2.0.H.264-NTb", "Newspaper Title", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })]
        [TestCase("Newspaper Title S01 - S07 BluRay 1080p x264 REPACK -SacReD", "Newspaper Title", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Newspaper Title Season 01-07 BluRay 1080p x264 REPACK -SacReD", "Newspaper Title", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Newspaper Title Season 01 - Season 07 BluRay 1080p x264 REPACK -SacReD", "Newspaper Title", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Newspaper Title Complete Newspaper S01 S04 (1080p BluRay x265 HEVC 10bit AAC 5.1 Vyndros)", "Newspaper Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Newspaper Title S01 S04 (1080p BluRay x265 HEVC 10bit AAC 5.1 Vyndros)", "Newspaper Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Newspaper Title S01 04 (1080p BluRay x265 HEVC 10bit AAC 5.1 Vyndros)", "Newspaper Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Newspaper Title S01 S02 S03 S04", "Newspaper Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Newspaper Title S01 S03 S04", "Newspaper Title", new[] { 1, 3, 4 })]
        [TestCase("Newspaper Title S01 S04", "Newspaper Title", new[] { 1, 2, 3, 4 })]
        [TestCase("[Group] Newspaper Title S01-04 (BD 1080p) [Dual Audio]", "Newspaper Title", new[] { 1, 2, 3, 4 })]
        [TestCase("[Group] Newspaper Title S01-S04 (BD 1080p)", "Newspaper Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Newspaper Title S01-S03 4K 2160p WEB-DL x265-GRP", "Newspaper Title", new[] { 1, 2, 3 })]
        public void should_parse_multi_season_release(string postTitle, string title, int[] expectedSeasons)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.NewspaperTitle.Should().Be(title);
            result.IssueNumbers.Should().BeEmpty();
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeTrue();
            result.IsPartialSeason.Should().BeFalse();
            result.IsMultiSeason.Should().BeTrue();
            result.SeasonNumbers.Should().Equal(expectedSeasons);
        }

        [TestCase("30.Newspaper.Season.04.HDTV.XviD-DIMENSION", 4)]
        [TestCase("Newsarr.and.Newspaper.S02.720p.x264-DIMENSION", 2)]
        [TestCase("[Group] Newspaper Title S02 [1080p]", 2)]
        [TestCase("[Group] Newspaper Title 2 S01 [BD 1080p]", 1)]
        public void should_not_be_multi_season_for_a_single_season_release(string postTitle, int season)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.IsMultiSeason.Should().BeFalse();
            result.SeasonNumbers.Should().Equal(season);
        }

        [Test]
        public void should_not_parse_season_folders()
        {
            var result = Parser.Parser.ParseTitle("Season 3");
            result.Should().BeNull();
        }
    }
}
