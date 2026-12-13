using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class SearchNewspaperComparerFixture : CoreTest
    {
        private List<Newspaper> _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = new List<Newspaper>();
        }

        private void WithNewspaper(string title)
        {
            _newspaper.Add(new Newspaper { Title = title });
        }

        [Test]
        public void should_prefer_the_walking_dead_over_talking_dead_when_searching_for_the_walking_dead()
        {
            WithNewspaper("Talking Dead");
            WithNewspaper("The Walking Dead");

            _newspaper.Sort(new SearchNewspaperComparer("the walking dead"));

            _newspaper.First().Title.Should().Be("The Walking Dead");
        }

        [Test]
        public void should_prefer_the_walking_dead_over_talking_dead_when_searching_for_walking_dead()
        {
            WithNewspaper("Talking Dead");
            WithNewspaper("The Walking Dead");

            _newspaper.Sort(new SearchNewspaperComparer("walking dead"));

            _newspaper.First().Title.Should().Be("The Walking Dead");
        }

        [Test]
        public void should_prefer_blacklist_over_the_blacklist_when_searching_for_blacklist()
        {
            WithNewspaper("The Blacklist");
            WithNewspaper("Blacklist");

            _newspaper.Sort(new SearchNewspaperComparer("blacklist"));

            _newspaper.First().Title.Should().Be("Blacklist");
        }

        [Test]
        public void should_prefer_the_blacklist_over_blacklist_when_searching_for_the_blacklist()
        {
            WithNewspaper("Blacklist");
            WithNewspaper("The Blacklist");

            _newspaper.Sort(new SearchNewspaperComparer("the blacklist"));

            _newspaper.First().Title.Should().Be("The Blacklist");
        }
    }
}
