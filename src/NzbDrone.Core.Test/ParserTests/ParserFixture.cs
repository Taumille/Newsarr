using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ParserFixture : CoreTest
    {
        [TestCase("Bad Format", "badformat")]
        [TestCase("The Daily Newspaper -", "thedailynewspaper")]
        [TestCase("The Newspaper Bros. (2006)", "thenewspaperbros2006")]
        [TestCase("Newspaper (2011)", "newspaper2011")]
        [TestCase("Newspaper Title 0", "newspapertitle0")]
        [TestCase("Newspaper of the Day", "newspaperday")]
        [TestCase("Newspaper of the Day 2", "newspaperday2")]
        [TestCase("Newspaper Title - 2024-10-11 - Issue Title", "newspapertitle")]
        [TestCase("The.Newspaper.Title.2024.10.11.Issue.Title", "thenewspapertitle")]
        public void should_parse_newspaper_name(string postTitle, string title)
        {
            var result = Parser.Parser.ParseNewspaperName(postTitle).CleanNewspaperTitle();
            result.Should().Be(title.CleanNewspaperTitle());
        }

        [Test]
        public void should_remove_accents_from_title()
        {
            const string title = "Seri\u00E0es";

            title.CleanNewspaperTitle().Should().Be("seriaes");
        }

        [TestCase("Sonar TV - Newspaper Title : 02 Road From Code.mp4")]
        public void should_clean_up_invalid_path_characters(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle);
        }

        [TestCase("Newspaper Title - 2024-10-11 - Issue Title", "Newspaper Title")]
        public void should_parse_newspaper_title(string postTitle, string title)
        {
            Parser.Parser.ParseTitle(postTitle).NewspaperTitle.Should().Be(title);
        }

        [TestCase("Newspaper.Title.2004.2024.10.11.pilot.720p.hdtv", "Newspaper Title", 2004)]
        [TestCase("Newspaper.Title.2024.10.11.pilot.720p.hdtv", "Newspaper Title", 0)]
        public void should_parse_newspaper_title_info(string postTitle, string titleWithoutYear, int year)
        {
            var newspaperTitleInfo = Parser.Parser.ParseTitle(postTitle).NewspaperTitleInfo;
            newspaperTitleInfo.TitleWithoutYear.Should().Be(titleWithoutYear);
            newspaperTitleInfo.Year.Should().Be(year);
        }
    }
}
