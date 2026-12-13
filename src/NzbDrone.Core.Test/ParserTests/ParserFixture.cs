using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ParserFixture : CoreTest
    {
        [TestCase("Newspaper Title - 4x05 - Title", "newspapertitle")]
        [TestCase("Newspaper & Title - 4x05 - Title", "newspapertitle")]
        [TestCase("Bad Format", "badformat")]
        [TestCase("Mad Newspaper - Season 1 [Bluray720p]", "madnewspaper")]
        [TestCase("Mad Newspaper - Season 1 [Bluray1080p]", "madnewspaper")]
        [TestCase("The Daily Newspaper -", "thedailynewspaper")]
        [TestCase("The Newspaper Bros. (2006)", "thenewspaperbros2006")]
        [TestCase("Newspaper (2011)", "newspaper2011")]
        [TestCase("Newspaper Time S02 720p HDTV x264 CRON", "newspapertime")]
        [TestCase("Newspaper Title 0", "newspapertitle0")]
        [TestCase("Newspaper of the Day", "newspaperday")]
        [TestCase("Newspaper of the Day 2", "newspaperday2")]
        [TestCase("[ www.Torrenting.com ] - Newspaper.S03E14.720p.HDTV.X264-DIMENSION", "newspaper")]
        [TestCase("www.Torrenting.com - Newspaper.S03E14.720p.HDTV.X264-DIMENSION", "newspaper")]
        [TestCase("Newspaper S02E09 HDTV x264-2HD [eztv]-[rarbg.com]", "newspaper")]
        [TestCase("Newspaper.911.S01.DVDRip.DD2.0.x264-DEEP", "newspaper 911")]
        [TestCase("www.Torrenting.org - Newspaper.S03E14.720p.HDTV.X264-DIMENSION", "newspaper")]
        public void should_parse_newspaper_name(string postTitle, string title)
        {
            var result = Parser.Parser.ParseNewspaperName(postTitle).CleanNewspaperTitle();
            result.Should().Be(title.CleanNewspaperTitle());
        }

        [TestCase("Newspaper S03E14 720p HDTV X264-DIMENSION", "Newspaper")]
        [TestCase("Newspaper.S03E14.720p.HDTV.X264-DIMENSION", "Newspaper")]
        [TestCase("Newspaper-S03E14-720p-HDTV-X264-DIMENSION", "Newspaper")]
        [TestCase("Newspaper_S03E14_720p_HDTV_X264-DIMENSION", "Newspaper")]
        [TestCase("Newspaper 2022 S03E14 720p HDTV X264-DIMENSION", "Newspaper", 2022)]
        [TestCase("Newspaper (2022) S03E14 720p HDTV X264-DIMENSION", "Newspaper", 2022)]
        [TestCase("Newspaper.2022.S03E14.720p.HDTV.X264-DIMENSION", "Newspaper", 2022)]
        [TestCase("Newspaper-2022-S03E14-720p-HDTV-X264-DIMENSION", "Newspaper", 2022)]
        [TestCase("Newspaper_2022_S03E14_720p_HDTV_X264-DIMENSION", "Newspaper", 2022)]
        [TestCase("1234 S03E14 720p HDTV X264-DIMENSION", "1234")]
        [TestCase("1234.S03E14.720p.HDTV.X264-DIMENSION", "1234")]
        [TestCase("1234-S03E14-720p-HDTV-X264-DIMENSION", "1234")]
        [TestCase("1234_S03E14_720p_HDTV_X264-DIMENSION", "1234")]
        [TestCase("1234 2022 S03E14 720p HDTV X264-DIMENSION", "1234", 2022)]
        [TestCase("1234 (2022) S03E14 720p HDTV X264-DIMENSION", "1234", 2022)]
        [TestCase("1234.2022.S03E14.720p.HDTV.X264-DIMENSION", "1234", 2022)]
        [TestCase("1234-2022-S03E14-720p-HDTV-X264-DIMENSION", "1234", 2022)]
        [TestCase("1234_2022_S03E14_720p_HDTV_X264-DIMENSION", "1234", 2022)]
        [TestCase("Newspaper 2099 S03E14 720p HDTV X264-DIMENSION", "Newspaper", 2099)]
        [TestCase("Newspaper 2099 (2026) S03E14 720p HDTV X264-DIMENSION", "Newspaper 2099", 2026)]
        [TestCase("Newspaper.2099.2026.S03E14.720p.HDTV.X264-DIMENSION", "Newspaper 2099", 2026)]
        [TestCase("Newspaper (2022) (US) S03E14 720p HDTV X264-DIMENSION", "Newspaper", 2022)]
        [TestCase("Newspaper 2099 (2026) {tvdb-12345} S03E14 720p HDTV X264-DIMENSION", "Newspaper 2099", 2026)]
        public void should_parse_newspaper_title_info(string postTitle, string titleWithoutYear, int year = 0)
        {
            var newspaperTitleInfo = Parser.Parser.ParseTitle(postTitle).NewspaperTitleInfo;
            newspaperTitleInfo.TitleWithoutYear.Should().Be(titleWithoutYear);
            newspaperTitleInfo.Year.Should().Be(year);
        }

        [Test]
        public void should_remove_accents_from_title()
        {
            const string title = "Seri\u00E0es";

            title.CleanNewspaperTitle().Should().Be("seriaes");
        }

        [TestCase("Sonar TV - Newspaper Title : 02 Road From Code [S04].mp4")]
        public void should_clean_up_invalid_path_characters(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle);
        }

        [TestCase("[scnzbefnet][509103] 2.Developers.Newspaper.S03E18.720p.HDTV.X264-DIMENSION", "2 Developers Newspaper")]
        public void should_remove_request_info_from_title(string postTitle, string title)
        {
            Parser.Parser.ParseTitle(postTitle).NewspaperTitle.Should().Be(title);
        }

        [TestCase("Newspaper.S01E02.Chained.Title.mkv")]
        [TestCase("Show - S01E01 - Title.avi")]
        public void should_parse_quality_from_extension(string title)
        {
            Parser.Parser.ParseTitle(title).Quality.Quality.Should().NotBe(Quality.Unknown);
            Parser.Parser.ParseTitle(title).Quality.SourceDetectionSource.Should().Be(QualityDetectionSource.Extension);
            Parser.Parser.ParseTitle(title).Quality.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Extension);
        }

        [TestCase("Newspaper.S01E02.Chained.Title.mkv", "Newspaper.S01E02.Chained.Title")]
        public void should_parse_releasetitle(string path, string releaseTitle)
        {
            var result = Parser.Parser.ParseTitle(path);
            result.ReleaseTitle.Should().Be(releaseTitle);
        }

        [TestCase("Босх: Спадок (S2E1) / Newspaper: Legacy (S2E1) (2023) WEB-DL 1080p Ukr/Eng | sub Eng", "Босх: Спадок", "Newspaper: Legacy")]
        [TestCase("Босх: Спадок / Newspaper: Legacy / S2E1-4 of 10 (2023) WEB-DL 1080p Ukr/Eng | sub Eng", "Босх: Спадок", "Newspaper: Legacy")]
        [TestCase("Босх: Спадок AKA Newspaper: Legacy S02 1080p NF WEB-DL Dual- Audio DD+ 5.1 Atmos H.264-APEX", "Босх: Спадок", "Newspaper: Legacy")]
        [TestCase("Босх.Спадок.AKA.Newspaper.Legacy.S02.1080p.NF.WEB-DL.DUAL.DDP5.1.Atmos.H.264-APEX", "Босх Спадок", "Newspaper Legacy")]
        [TestCase("[Judas] Newspaper E (Newspaper J) (Season 04) [1080p][HEVC x265 10bit][Dual-Audio][Multi-Subs] (Batch)", "Newspaper E", "Newspaper J")]
        [TestCase("Serie / Newspaper [S01E02] [MULTI] [1080p] [HMAX] [WEB-DL] [H.264] [DDP5.1.Atmos-K83] [Lektor i Napisy PL]", "Serie", "Newspaper")]
        public void should_parse_multiple_newspaper_titles(string postTitle, params string[] titles)
        {
            var newspaperTitleInfo = Parser.Parser.ParseTitle(postTitle).NewspaperTitleInfo;
            newspaperTitleInfo.AllTitles.Should().BeEquivalentTo(titles);
        }

        [TestCase("[Reza] Newspaper in Russian - S01E08 [WEBRip 1080p HEVC AAC] (Dual Audio) (Tokidoki Bosotto Russiago de Dereru Tonari no Alya-san)", "Unknown")]
        public void should_parse_language_after_parsing_title(string postTitle, string expectedLanguage)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Languages.Count.Should().Be(1);
            result.Languages.Should().Contain((Language)expectedLanguage);
        }
    }
}
