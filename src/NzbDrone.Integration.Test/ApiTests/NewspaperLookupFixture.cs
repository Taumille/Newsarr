using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Integration.Test.ApiTests
{
    [TestFixture]
    public class NewspaperLookupFixture : IntegrationTest
    {
        [TestCase("archer", "Archer (2009)")]
        [TestCase("90210", "90210")]
        public void lookup_new_newspaper_by_title(string term, string title)
        {
            var newspaper = Newspaper.Lookup(term);

            newspaper.Should().NotBeEmpty();
            newspaper.Should().Contain(c => c.Title == title);
        }

        [Test]
        public void lookup_new_newspaper_by_tvdbid()
        {
            var newspaper = Newspaper.Lookup("tvdb:266189");

            newspaper.Should().NotBeEmpty();
            newspaper.Should().Contain(c => c.Title == "The Blacklist");
        }

        [Test]
        [Ignore("Unreliable")]
        public void lookup_random_newspaper_using_asterix()
        {
            var newspaper = Newspaper.Lookup("*");

            newspaper.Should().NotBeEmpty();
        }
    }
}
