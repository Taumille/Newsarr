using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class NewspaperTitleInfoFixture : CoreTest
    {
        [Test]
        public void should_have_year_zero_when_title_doesnt_have_a_year()
        {
            const string title = "Newspaper.Title.2024.10.11.pilot.720p.hdtv";

            var result = Parser.Parser.ParseTitle(title).NewspaperTitleInfo;

            result.Year.Should().Be(0);
        }

        [Test]
        public void should_have_same_title_for_title_and_title_without_year_when_title_doesnt_have_a_year()
        {
            const string title = "Newspaper.Title.2024.10.11.pilot.720p.hdtv";

            var result = Parser.Parser.ParseTitle(title).NewspaperTitleInfo;

            result.Title.Should().Be(result.TitleWithoutYear);
        }

        [Test]
        public void should_have_year_when_title_has_a_year()
        {
            const string title = "Newspaper.Title.2004.2024.10.11.pilot.720p.hdtv";

            var result = Parser.Parser.ParseTitle(title).NewspaperTitleInfo;

            result.Year.Should().Be(2004);
        }

        [Test]
        public void should_have_year_in_title_when_title_has_a_year()
        {
            const string title = "Newspaper.Title.2004.2024.10.11.pilot.720p.hdtv";

            var result = Parser.Parser.ParseTitle(title).NewspaperTitleInfo;

            result.Title.Should().Be("Newspaper Title 2004");
        }

        [Test]
        public void should_title_without_year_should_not_contain_year()
        {
            const string title = "Newspaper.Title.2004.2024.10.11.pilot.720p.hdtv";

            var result = Parser.Parser.ParseTitle(title).NewspaperTitleInfo;

            result.TitleWithoutYear.Should().Be("Newspaper Title");
        }
    }
}
