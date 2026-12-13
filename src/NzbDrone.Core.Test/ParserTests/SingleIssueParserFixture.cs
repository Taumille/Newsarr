using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SingleIssueParserFixture : CoreTest
    {
        [TestCase("Newspaper.With.Title.S02E15", "Newspaper With Title", 2, 15)]
        [TestCase("Newspaper.and.a.Title.103.720p.HDTV.X264-DIMENSION", "Newspaper and a Title", 1, 3)]
        [TestCase("Newspaper.and.a.Title.113.720p.HDTV.X264-DIMENSION", "Newspaper and a Title", 1, 13)]
        [TestCase("Newspaper.and.a.Title.1013.720p.HDTV.X264-DIMENSION", "Newspaper and a Title", 10, 13)]
        [TestCase("Newspaper.Title.4x05.HDTV.XviD-LOL", "Newspaper Title", 4, 5)]
        [TestCase("Newspaper.Title.S03E06.DVDRip.XviD-WiDE", "Newspaper Title", 3, 6)]
        [TestCase("Newspaper.Title.S10E27.WS.DSR.XviD-2HD", "Newspaper Title", 10, 27)]
        [TestCase("Newspaper.Title.2010.S02E14.HDTV.XviD-LOL", "Newspaper Title 2010", 2, 14)]
        [TestCase("Newspaper Title 0 S01E19 720p WEB DL DD5 1 H 264 NT", "Newspaper Title 0", 1, 19)]
        [TestCase("The Newspaper Title S01E14 A Message Back 720p WEB DL DD5 1 H264 SURFER", "The Newspaper Title", 1, 14)]
        [TestCase("Newspaper Title S01E07 WS PDTV XviD FUtV", "Newspaper Title", 1, 7)]
        [TestCase("Newspaper.Title.S03E19.DVDRip.XviD-OSiTV", "Newspaper Title", 3, 19)]
        [TestCase("S03E09 WS PDTV XviD FUtV", "", 3, 9)]
        [TestCase("5x10 WS PDTV XviD FUtV", "", 5, 10)]
        [TestCase("Newspaper.Title.2009.S01E14.HDTV.XviD-LOL", "Newspaper Title 2009", 1, 14)]
        [TestCase("Newspaper.Title.1995.S03E20.HDTV.XviD-LOL", "Newspaper Title 1995", 3, 20)]
        [TestCase("Newspaper.Title.S03E115.DVDRip.XviD-OSiTV", "Newspaper Title", 3, 115)]
        [TestCase(@"Newspaper Title - S02E21 - 94 Meetings - 720p TV.mkv", "Newspaper Title", 2, 21)]
        [TestCase(@"24-7 Newspaper - Title - Road to the Newsarr - S01E03 - Issue 3.mkv", "24-7 Newspaper - Title - Road to the Newsarr", 1, 3)]
        [TestCase("Newspaper.Title.Inc.S03E19.DVDRip.\"XviD\"-OSiTV", "Newspaper Title Inc", 3, 19)]
        [TestCase("Newspaper Title-0 (2010) - 1x05 - Missing Title", "Newspaper Title-0 (2010)", 1, 5)]
        [TestCase("Newspaper Title-0 (2010) - 1x05 - Title", "Newspaper Title-0 (2010)", 1, 5)]
        [TestCase("Newspaper Title - S06E13 - 5 to 9 [DVD]", "Newspaper Title", 6, 13)]
        [TestCase("Newspaper Title - S02E21 - 18-5-4", "Newspaper Title", 2, 21)]
        [TestCase("Newspaper.Title.S01E07.21.0.Jump.Street.720p.WEB-DL.DD5.1.h.264-KiNGS", "Newspaper Title", 1, 7)]
        [TestCase("Newspaper.Title.525", "Newspaper Title", 5, 25)]
        [TestCase("Newspaper Title - 10x12 - 24 Hour Propane People [SDTV]", "Newspaper Title", 10, 12)]
        [TestCase("Newspaper Title S01E06 3 Beers For Batali DVDRip XviD SPRiNTER", "Newspaper Title", 1, 6)]
        [TestCase("24 7 Newspaper-Title - Road to the Newsarr Part01 720p HDTV x264 ORENJI", "24 7 Newspaper-Title - Road to the Newsarr", 1, 1)]
        [TestCase("24 7 Newspaper-Title - Road to the Newsarr Part 02 720p HDTV x264 ORENJI", "24 7 Newspaper-Title - Road to the Newsarr", 1, 2)]
        [TestCase("24-7 Newspaper-Title - Road to the Newsarr - S01E01 - Part 1", "24-7 Newspaper-Title - Road to the Newsarr", 1, 1)]
        [TestCase("S6E02-Unwrapped-(Playing With Food) - [DarkData]", "", 6, 2)]
        [TestCase("S06E03-Unwrapped-(Number Ones Unwrapped) - [DarkData]", "", 6, 3)]
        [TestCase("Newspaper Title S02E21 18 5 4 720p WEB DL DD5 1 h 264 EbP", "Newspaper Title", 2, 21)]
        [TestCase("01x04 - Halloween, Part 1 - 720p WEB-DL", "", 1, 4)]
        [TestCase("newspaper.s03.e05.ws.dvdrip.xvid-m00tv", "newspaper", 3, 5)]
        [TestCase("newspaper.2009.416.hdtv-lol", "newspaper 2009", 4, 16)]
        [TestCase("newspaper.six-0.2010.217.hdtv-lol", "newspaper six-0 2010", 2, 17)]
        [TestCase("Newspaper Title - S1936E18 - I Love to Singa", "Newspaper Title", 1936, 18)]
        [TestCase("Newspaper_Title!_-_7x6_-_The_Scarlett_Getter_[SDTV]", "Newspaper Title!", 7, 6)]
        [TestCase("Newspaper_Title_-_1x1_-_Live_and_Learn_[HDTV-720p]", "Newspaper Title", 1, 1)]
        [TestCase("Top Newspaper - 07x03 - 2005.11.70", "Top Newspaper", 7, 3)]
        [TestCase("Newspaper.S04E09.Swan.Song.1080p.WEB-DL.DD5.1.H.264-ECI", "Newspaper", 4, 9)]
        [TestCase("S08E20 50-50 Carla [DVD]", "", 8, 20)]
        [TestCase("Newspaper S08E20 50-50 Carla [DVD]", "Newspaper", 8, 20)]
        [TestCase("S02E10 6-50 to SLC [SDTV]", "", 2, 10)]
        [TestCase("Developers & Coders S02E10 6-50 to SLC [SDTV]", "Developers & Coders", 2, 10)]
        [TestCase("The_Big_Newspaper_Title_-_6x12_-_The_Code_Review_Equivalency_[HDTV-720p]", "The Big Newspaper Title", 6, 12)]
        [TestCase("Newspaper_Title.19x06.720p_HDTV_x264-FoV", "Newspaper Title", 19, 6)]
        [TestCase("Newspaper.S03E10.Alexandra.720p.WEB-DL.AAC2.0.H.264-CROM.mkv", "Newspaper", 3, 10)]
        [TestCase("(Newspaper of Title s03 e - \"Newspaper of Title Season 3 Issue 10\"", "Newspaper of Title", 3, 10)]
        [TestCase("Newspaper.Hunters.Galatic.S05E607.720p.hdtv.x264", "Newspaper Hunters Galatic", 5, 607)]
        [TestCase("Newspaper.Time.With.Dev1.And.Dev2.S01E20.720p.BluRay.x264-DEiMOS", "Newspaper Time With Dev1 And Dev2", 1, 20)]
        [TestCase("Newspaper.S01E04.2-45.PM.[HDTV-720p].mkv", "Newspaper", 1, 4)]
        [TestCase("S01E04", "", 1, 4)]
        [TestCase("1x04", "", 1, 4)]
        [TestCase("10.Lines.You.Know.About.Code.S02E04.Prohibition.HDTV.XviD-AFG", "10 Lines You Know About Code", 2, 4)]
        [TestCase("30 Newspaper - S01E01 - Pilot.avi", "30 Newspaper", 1, 1)]
        [TestCase("666 Newspaper Title - S01E01", "666 Newspaper Title", 1, 1)]
        [TestCase("Newspaper 13 - S01E01", "Newspaper 13", 1, 1)]
        [TestCase("Don't Ever Trust The B---- in Code 23.S01E01", "Don't Ever Trust The B---- in Code 23", 1, 1)]
        [TestCase("Warehouse.13.S01E01", "Warehouse 13", 1, 1)]
        [TestCase("Never.Trust.The.B----.in.Code.23.S01E01", "Never Trust The B---- in Code 23", 1, 1)]
        [TestCase("42 S01E01", "42", 1, 1)]
        [TestCase("69.S01E01", "69", 1, 1)]
        [TestCase("Newspaper - 2x12 - The Choice [HDTV-1080p].mkv", "Newspaper", 2, 12)]
        [TestCase("Newspaper - 2x4 - New Car Smell [HDTV-1080p].mkv", "Newspaper", 2, 4)]
        [TestCase("Top Newspaper - 06x11 - 2005.08.07", "Top Newspaper", 6, 11)]
        [TestCase("The_Newspaper_US_s06e19_04.28.2014_hdtv.x264.Poke.mp4", "The Newspaper US", 6, 19)]
        [TestCase("the.Newspaper.110.hdtv-lol", "the Newspaper", 1, 10)]
        [TestCase("2009x09 [SDTV].avi", "", 2009, 9)]
        [TestCase("S2009E09 [SDTV].avi", "", 2009, 9)]
        [TestCase("Newspaper Week S2009E09 [SDTV].avi", "Newspaper Week", 2009, 9)]
        [TestCase("St_Newspaper_209_Aids_And_Comfort", "St Newspaper", 2, 9)]
        [TestCase("[Impatience] Newspaper - 0x01 [720p][34073169].mkv", "Newspaper", 0, 1)]
        [TestCase("Newspaper.Title.S15.E06.City.Sushi", "Newspaper Title", 15, 6)]
        [TestCase("Newspaper Title - S15 E06 - City Code", "Newspaper Title", 15, 6)]
        [TestCase("Newspaper S1-E1-WEB-DL-1080p-NZBgeek", "Newspaper", 1, 1)]
        [TestCase("Newspaper S1E1-WEB-DL-1080p-NZBgeek", "Newspaper", 1, 1)]
        [TestCase("Newspaper.S010E16.720p.HDTV.X264-DIMENSION", "Newspaper", 10, 16)]
        [TestCase("[ www.Torrenting.com ] - Newspaper.2012.S02E17.720p.HDTV.X264-DIMENSION", "Newspaper 2012", 2, 17)]
        [TestCase("Newspaper.2012.S02E18.720p.HDTV.X264-DIMENSION.mkv", "Newspaper 2012", 2, 18)]
        [TestCase("Newspaper - Season 1 - Issue 01 (Resolution).avi", "Newspaper", 1, 1)]
        [TestCase("5x09 - 100 [720p WEB-DL].mkv", "", 5, 9)]
        [TestCase("1x03 - 274 [1080p BluRay].mkv", "", 1, 3)]
        [TestCase("1x03 - The 112th Congress [1080p BluRay].mkv", "", 1, 3)]
        [TestCase("Newspaper.2012.S02E14.720p.HDTV.X264-DIMENSION [PublicHD].mkv", "Newspaper 2012", 2, 14)]

        // [TestCase("Sex And The City S6E15 - Catch-38 [RavyDavy].avi", "Sex And The City", 6, 15)] // -38 is getting treated as abs number
        [TestCase("Newspaper.2009.S06E03.720p.HDTV.X264-DIMENSION [PublicHD].mkv", "Newspaper 2009", 6, 3)]
        [TestCase("20-1.2014.S02E01.720p.HDTV.x264-CROOKS", "20-1 2014", 2, 1)]
        [TestCase("Newspaper - S01E09 - Debate 109", "Newspaper", 1, 9)]
        [TestCase("Newspaper - S02E02 - My Maserati Does 185", "Newspaper", 2, 2)]
        [TestCase("6x13 - The Newspaper Show 100th Issue Special", "", 6, 13)]

        // [TestCase("Newspaper - S01E01 - Genesis 101 [HDTV-720p]", "Newspaper", 1, 1)]
        // [TestCase("The Newspaper S02E01 HDTV x264-KILLERS [eztv]", "The Newspaper", 2, 1)]
        [TestCase("The Newspaper And the Show - S41 E10478 - 2014-08-15", "The Newspaper And the Show", 41, 10478)]
        [TestCase("The Newspaper And the Show - S42 E10591 - 2015-01-27", "The Newspaper And the Show", 42, 10591)]
        [TestCase("Newspaper Title [1x05] Issue Title", "Newspaper Title", 1, 5)]
        [TestCase("Newspaper Title [S01E05] Issue Title", "Newspaper Title", 1, 5)]
        [TestCase("Newspaper Title Season 01 Issue 05 720p", "Newspaper Title", 1, 5)]

        // [TestCase("Off the Newspaper - 101 - Developers (460p.x264.vorbis-2.0) [449].mkv", "Off the Newspaper", 1, 1)]
        [TestCase("The Newspaper And the Show - S42 E10713 - 2015-07-20.mp4", "The Newspaper And the Show", 42, 10713)]
        [TestCase("Newspaper.103.hdtv-lol[ettv].mp4", "Newspaper", 1, 3)]
        [TestCase("Newspaper - 01x02 - The Rooster Prince - [itz_theo]", "Newspaper", 1, 2)]
        [TestCase("Newspaper (2009) - [06x16] - Room 147.mp4", "Newspaper (2009)", 6, 16)]
        [TestCase("grp-zoos01e11-1080p", "grp-zoo", 1, 11)]
        [TestCase("grp-zoo-s01e11-1080p", "grp-zoo", 1, 11)]
        [TestCase("Newspaper!.S2016E14.2016-01-20.avi", "Newspaper!", 2016, 14)]
        [TestCase("John.Smith.The.Newspaper.Title.5of9.The.Universe.Of.Development.1990.DVDRip.x264-HANDJOB", "John Smith The Newspaper Title", 1, 5)]
        [TestCase("Judge Developer 2016 02 25 S20E142", "Judge Developer", 20, 142)]
        [TestCase("Judge Developer 2016 02 25 S20E143", "Judge Developer", 20, 143)]
        [TestCase("Red Show - S02 - E06 - Parallel Newspaper", "Red Show", 2, 6)]
        [TestCase("App.Newsarr.Made.in.Canada.Part.Two.720p.HDTV.x264-2HD", "App Newsarr Made in Canada", 1, 2)]
        [TestCase("The.100000.Newspaper.Title.2016.S01E05.720p.HDTV.x264-W4F", "The 100000 Newspaper Title 2016", 1, 5)]
        [TestCase("Newspaper S01E02 (22 October 2016) HDTV 720p [Webrip]", "Newspaper", 1, 2)]
        [TestCase("this.is.a.show.2015.0308-yestv", "this is a show 2015", 3, 8)]
        [TestCase("Newspaper - S2016E231", "Newspaper", 2016, 231)]
        [TestCase("Newspaper - 2016x231", "Newspaper", 2016, 231)]
        [TestCase("Short.Newspaper.S26E022.HDTV.x264-FiHTV", "Short Newspaper", 26, 22)]
        [TestCase("Super.Newspaper.S01.Ep06.1080p.BluRay.DTS.x264-MiR", "Super Newspaper", 1, 6)]
        [TestCase("Newspaper 104 - S01E07 The Developers [SDTV]", "Newspaper 104", 1, 7)]
        [TestCase("11-02 The Newspaper Reaction (HD).m4v", "", 11, 2)]
        [TestCase("Plus Newspaper la title - S14E3533 FRENCH WEBRIP H.264 AAC (09.05.2018)", "Plus Newspaper la title", 14, 3533)]
        [TestCase("The Newspaper - S01E02 - Earth Skills HDTV-1080p AVC DTS [EN+FR+ES+PT+DA+FI+NB+SV]", "The Newspaper", 1, 2)]
        [TestCase("Newspaper Title - S01E01 - Day 100 [SDTV]", "Newspaper Title", 1, 1)]
        [TestCase("Newspaper.Title.S01.Ep.01.English.AC3.DL.1080p.BluRay-Newsarr", "Newspaper Title", 1, 1)]
        [TestCase("Newspaper.Title.S01.E.01.English.AC3.DL.1080p.BluRay-Newsarr", "Newspaper Title", 1, 1)]
        [TestCase("Newspaper.Title.S01.Ep01.English.AC3.DL.1080p.BluRay-Newsarr", "Newspaper Title", 1, 1)]
        [TestCase("Newspaper.Title.S01.E01.English.AC3.DL.1080p.BluRay-Newsarr", "Newspaper Title", 1, 1)]
        [TestCase("Newspaper.Title.S01EP01.English.AC3.DL.1080p.BluRay-Newsarr", "Newspaper Title", 1, 1)]
        [TestCase("tvs-amgo-dd51-dl-7p-azhd-x264-103", "tvs-amgo-dd51-dl-7p-azhd", 1, 3)]
        [TestCase("Newspaper Title - S01E01 [AC3 5.1 Castellano][www.descargas2020.org]", "Newspaper Title", 1, 1)]
        [TestCase("Newspaper Title - [02x01] - Issue 1", "Newspaper Title", 2, 1)]
        [TestCase("Newspaper.Title.Of.S01E01.xyz", "Newspaper Title Of", 1, 1)]
        [TestCase("[RlsGrp] Newspaper Title - S01E27 - 24-Hour", "Newspaper Title", 1, 27)]
        [TestCase("Newspaper Title - S02E01 1920x910", "Newspaper Title", 2, 1)]
        [TestCase("Anime Title - S2020E1527 [1527] [2020-10-11] - Issue Title", "Anime Title", 2020, 1527)]
        [TestCase("Anime Title - S2010E994 [0994] [2010-02-28] - Issue Title [x264 720p][AAC 2ch][HS][Shion+GakiDave]", "Anime Title", 2010, 994)]
        [TestCase("Newspaper Title - Temporada 2 [HDTV 720p][Cap.201][AC3 5.1 Castellano][www.pctnew.com]", "Newspaper Title", 2, 1)]
        [TestCase("Newspaper Title - Temporada 2 [HDTV 720p][Cap.1901][AC3 5.1 Castellano][www.pctnew.com]", "Newspaper Title", 19, 1)]
        [TestCase("Newspaper Title 1x1", "Newspaper Title", 1, 1)]
        [TestCase("1x1", "", 1, 1)]
        [TestCase("Newspaper Title [2022] [S25E13] [PL] [720p] [WEB-DL-CZRG] [x264] ", "Newspaper Title [2022]", 25, 13)]
        [TestCase("Newspaper T Se.3 afl.3", "Newspaper T", 3, 3)]
        [TestCase("[Anime Chap] Anime Title! S01E09 [WEB 1080p] {OP & ED Lyrics} - Issue 9 (The Eminence in Shadow)", "Anime Title!", 1, 9)]
        [TestCase("[Anime Chap] Anime Title! S01E12 [WEB 1080p] {OP & ED Lyrics} - Issue 12 (The Eminence in Shadow)", "Anime Title!", 1, 12)]
        [TestCase("NewspaperTitle-S16E08-10426008-0.mkv", "NewspaperTitle", 16, 8)]
        [TestCase("Newspaper-S07E12-31st_Century_Fox-[Bluray-1080p].mkv", "Newspaper", 7, 12)]
        [TestCase("TheTitle-S12E13-3_Acts_of_God.mkv", "TheTitle", 12, 13)]
        [TestCase("Newspaper Title - Temporada 2 [HDTV 720p][Cap.408]", "Newspaper Title", 4, 8)]
        [TestCase("Newspaper Title [HDTV][Cap.104](website.com).avi", "Newspaper Title", 1, 4)]
        [TestCase("Newspaper Title [HDTV][Cap.402](website.com).avi", "Newspaper Title", 4, 2)]
        [TestCase("Newspaper Title [HDTV 720p][Cap.101](website.com).mkv", "Newspaper Title", 1, 1)]
        [TestCase("Босх: Спадок (S2E1) / Newspaper: Legacy (S2E1) (2023) WEB-DL 1080p Ukr/Eng | sub Eng", "Newspaper: Legacy", 2, 1)]
        [TestCase("Босх: Спадок / Newspaper: Legacy / S2E1 of 10 (2023) WEB-DL 1080p Ukr/Eng | sub Eng", "Newspaper: Legacy", 2, 1)]
        [TestCase("Titles.s06e01.1999.BDRip.1080p.Ukr.Eng.AC3.Hurtom.TNU.Tenax555", "Titles", 6, 1)]
        [TestCase("Titles.s06.01.1999.BDRip.1080p.Ukr.Eng.AC3.Hurtom.TNU.Tenax555", "Titles", 6, 1)]
        [TestCase("[Judas] Newspaper Title (2024) - S01E14", "Newspaper Title (2024)", 1, 14)]
        [TestCase("[ReleaseGroup] NewspaperTitle S01E1 Webdl 1080p", "NewspaperTitle", 1, 1)]
        [TestCase("[SubsPlus+] Newspaper no Chill - S02E01 (NF WEB 1080p AVC AAC)", "Newspaper no Chill", 2, 1)]
        [TestCase("[SubsPlus+] Newspaper no Chill - S02E01v2 (NF WEB 1080p AVC AAC)", "Newspaper no Chill", 2, 1)]
        [TestCase("Newspaper - Temporada 1 - [HDTV 1080p][Cap.101](wolfmax4k.com)", "Newspaper", 1, 1)]
        [TestCase("Newspaper [HDTV 1080p][Cap.101](wolfmax4k.com)", "Newspaper", 1, 1)]
        [TestCase("Newspaper [HDTV 1080p][Cap. 101](wolfmax4k.com).mkv", "Newspaper", 1, 1)]
        [TestCase("Amazing Title (2024/S01E07/DSNP/WEB-DL/1080p/ESP/EAC3 5.1/ING/EAC3 5.1 Atmos/SUBS) SPWEB", "Amazing Title (2024)", 1, 7)]
        [TestCase("Mini Title (Miniserie) (2024/S01E07/DSNP/WEB-DL/1080p/ESP/EAC3 5.1/ING/EAC3 5.1 Atmos/SUBS) SPWEB", "Mini Title (2024)", 1, 7)]
        [TestCase("Newspaper.S006E18.Some.Title.Name-Part.1.1080p.WEB-DL.AAC2.0.H.264-Release", "Newspaper", 6, 18)]
        [TestCase("Newspaper.2006.S006E18.Some.Title.Name-Part.1.1080p.WEB-DL.AAC2.0.H.264-Release", "Newspaper 2006", 6, 18)]
        [TestCase("我的人间烟火.Fireworks.Newspaper.S01E01.2023.V2.1080p.WEB-DL.H264.AAC-SeeWEB", "Fireworks Newspaper", 1, 1)]
        [TestCase("Fireworks.Newspaper.S01E01.2023.V2.1080p.WEB-DL.H264.AAC-SeeWEB", "Fireworks Newspaper", 1, 1)]
        [TestCase("S3E3 - Seventeen Seconds [1080p]", "", 3, 3)]
        [TestCase("S3E3 - Part 3 Seventeen Seconds [1080p]", "", 3, 3)]
        [TestCase("S03E03 - Part 3 Seventeen Seconds [1080p]", "", 3, 3)]
        [TestCase("[VARYG] Newspaper at Age 29 S01E03 Rirui and Anyango 1080p CR WEB-DL AAC2.0 H.264 (29-sai Dokushin Chuuken Boukensha no Nichijou, Multi-Subs)", "Newspaper at Age 29", 1, 3)]
        [TestCase("Newspaper S093E081 1080p ALL4 WEB-DL AAC2 0 H 264-JJUNAHJAMESON", "Newspaper", 93, 81)]
        [TestCase("Newspaper S87E136 1080p WEB-DL x264-NGP", "Newspaper", 87, 136)]
        [TestCase("Newspaper S092E001 1080p ALL4 WEB-DL AAC2 0 H 264-JJunahJameson", "Newspaper", 92, 1)]
        [TestCase("Newspaper s90 e43 1080p HDTV AAC H264", "Newspaper", 90, 43)]
        [TestCase("Newspaper - S3E10 - Issue #3.10 - rus 720p WEBDL (LostFilm)", "Newspaper", 3, 10)]
        [TestCase("Newspaper - S03E10 - Issue #3.10 - rus 720p WEBDL (LostFilm)", "Newspaper", 3, 10)]

        // [TestCase("", "", 0, 0)]
        public void should_parse_single_issue(string postTitle, string title, int seasonNumber, int issueNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.IssueNumbers.Should().HaveCount(1);
            result.SeasonNumbers.Should().Equal(seasonNumber);
            result.IssueNumbers.First().Should().Be(issueNumber);
            result.NewspaperTitle.Should().Be(title);
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeFalse();
        }

        [TestCase("221208 ABC123 Newspaper Title Season 39 ep11.mp4", "ABC123 Newspaper Title", 39, 11)]
        [TestCase("221208 ABC123 Newspaper Title ep34[1080p60 H264].mp4", "ABC123 Newspaper Title", 1, 34)]
        [TestCase("221205 ABC123 17研究所！ #17.ts", "ABC123 17研究所！", 1, 17)]
        [TestCase("221201 Newspaper Title! ABC123 ep219[720p.h264].mp4", "Newspaper Title! ABC123", 1, 219)]
        [TestCase("221206 Newspaper Title! ep08(Tanaka Miku).ts", "Newspaper Title!", 1, 8)]
        [TestCase("210810 ABC123 Newspaper Title ep05.mp4", "ABC123 Newspaper Title", 1, 5)]
        [TestCase("221204 乃木坂工事中 ep389.mp4", "乃木坂工事中", 1, 389)]
        public void should_parse_japanese_variety_show_format(string postTitle, string title, int seasonNumber, int issueNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.IssueNumbers.Should().HaveCount(1);
            result.SeasonNumbers.Should().Equal(seasonNumber);
            result.IssueNumbers.First().Should().Be(issueNumber);
            result.NewspaperTitle.Should().Be(title);
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeFalse();
        }

        [TestCase("Newspaper Title S01E11.5 [SP]-The Poppies Bloom Red on the Battlefield", "Newspaper Title", 1, 11)]
        public void should_parse_decimal_number_as_special(string postTitle, string title, int seasonNumber, int issueNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.IssueNumbers.Should().HaveCount(1);
            result.SeasonNumbers.Should().Equal(seasonNumber);
            result.IssueNumbers.First().Should().Be(issueNumber);
            result.NewspaperTitle.Should().Be(title);
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeFalse();
            result.Special.Should().BeTrue();
        }

        [TestCase("Newspaper.Title.S06E01b.Fade.Out.Fade.in.Part.2.1080p.DSNP.WEB-DL.AAC2.0.H.264-FLUX", "Newspaper Title", 6, 1)]
        public void should_parse_split_issue(string postTitle, string title, int seasonNumber, int issueNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.IssueNumbers.Should().HaveCount(1);
            result.SeasonNumbers.Should().Equal(seasonNumber);
            result.IssueNumbers.First().Should().Be(issueNumber);
            result.NewspaperTitle.Should().Be(title);
            result.AbsoluteIssueNumbers.Should().BeEmpty();
            result.FullSeason.Should().BeFalse();
            result.IsSplitIssue.Should().BeTrue();
        }
    }
}
