using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class UrlFixture : CoreTest
    {
        [TestCase("[test-hyphen123.co.za] - The Daily Newspaper - 2023-05-26", "The Daily Newspaper")]
        [TestCase("www.test123.org - Newspaper Title - 2024-10-11 - Issue", "Newspaper Title")]
        [TestCase("[www.test.com] - Newspaper.Title.2024.10.11.Issue", "Newspaper Title")]

        public void should_not_parse_url_in_name(string postTitle, string title)
        {
            var result = Parser.Parser.ParseNewspaperName(postTitle).CleanNewspaperTitle();
            result.Should().Be(title.CleanNewspaperTitle());
        }

        [TestCase("Newspaper.2009.S01E14.English.HDTV.XviD-LOL[www.abb.com]", "LOL")]
        [TestCase("Newspaper 2009 S01E14 English HDTV XviD LOL[www.academy.org]", null)]
        [TestCase("Newspaper Now S05 EXTRAS DVDRip XviD RUNNER[www.aetna.net]", null)]
        [TestCase("Newspaper.Title.S01.EXTRAS.DVDRip.XviD-RUNNER[www.alfaromeo.io]", "RUNNER")]
        [TestCase("2020.Newspaper.2011.12.02.PDTV.XviD-C4TV[rarbg.to]", "C4TV")]
        [TestCase("Newspaper.Title.S01E14.English.HDTV.XviD-LOL[www.abbott.gov]", "LOL")]
        [TestCase("Newspaper 2020 S01E14 English HDTV XviD LOL[www.actor.org]", null)]
        [TestCase("Newspaper Live S05 EXTRAS DVDRip XviD RUNNER[www.agency.net]", null)]
        [TestCase("Newspaper.Title.S02.EXTRAS.DVDRip.XviD-RUNNER[www.airbus.io]", "RUNNER")]
        [TestCase("2021.Newspaper.2012.12.02.PDTV.XviD-C4TV[rarbg.to]", "C4TV")]
        [TestCase("Newspaper.2020.S01E14.English.HDTV.XviD-LOL[www.afl.com]", "LOL")]
        [TestCase("Newspaper 2021 S01E14 English HDTV XviD LOL[www.adult.org]", null)]
        [TestCase("Newspaper Future S05 EXTRAS DVDRip XviD RUNNER[www.allstate.net]", null)]
        [TestCase("Newspaper.Title.S03.EXTRAS.DVDRip.XviD-RUNNER[www.ally.io]", "RUNNER")]
        [TestCase("2022.Newspaper.2013.12.02.PDTV.XviD-C4TV[rarbg.to]", "C4TV")]

        public void should_not_parse_url_in_group(string title, string expected)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(expected);
        }
    }
}
