using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.NewspaperServiceTests
{
    [TestFixture]
    public class FindByTitleInexactFixture : CoreTest<NewspaperService>
    {
        private void GivenNewspaper(params Newspaper[] newspaper)
        {
            Mocker.GetMock<INewspaperRepository>()
                .Setup(s => s.FindByTitleInexact(It.IsAny<string>()))
                .Returns(new List<Newspaper>(newspaper));
        }

        [Test]
        public void should_return_newspaper_when_multiple_match_only_by_original_title()
        {
            var first = new Newspaper { Title = "Translated One", CleanTitle = "translatedone", CleanOriginalTitle = "kaguya" };
            var second = new Newspaper { Title = "Translated Two", CleanTitle = "translatedtwo", CleanOriginalTitle = "railgun" };

            GivenNewspaper(first, second);

            Subject.FindByTitleInexact("Kaguya Railgun 1080p").Should().Be(first);
        }

        [Test]
        public void should_prefer_leftmost_match_across_title_and_original_title()
        {
            var first = new Newspaper { Title = "Railgun", CleanTitle = "railgun" };
            var second = new Newspaper { Title = "Translated", CleanTitle = "translated", CleanOriginalTitle = "kaguya" };

            GivenNewspaper(first, second);

            Subject.FindByTitleInexact("Kaguya Railgun 1080p").Should().Be(second);
        }

        [Test]
        public void should_return_longest_match_when_multiple_newspaper_match()
        {
            var longest = new Newspaper { Id = 2, Title = "Show Extra", CleanTitle = "showextra" };

            GivenNewspaper(new Newspaper { Id = 1, Title = "Show", CleanTitle = "show" }, longest);

            Subject.FindByTitleInexact("Show.Extra.Special.Title").Should().Be(longest);
        }

        [Test]
        public void should_return_newspaper_when_its_title_and_original_title_are_the_same()
        {
            var match = new Newspaper { Id = 2, Title = "Show Extra", CleanTitle = "showextra", CleanOriginalTitle = "showextra" };

            GivenNewspaper(new Newspaper { Id = 1, Title = "Show", CleanTitle = "show" }, match);

            Subject.FindByTitleInexact("Show.Extra.Special.Title").Should().Be(match);
        }

        [Test]
        public void should_return_null_when_multiple_newspaper_match_equally()
        {
            GivenNewspaper(new Newspaper { Id = 1, Title = "Show", CleanTitle = "show" },
                        new Newspaper { Id = 2, Title = "Show", CleanTitle = "show" });

            Subject.FindByTitleInexact("Show.Special.Title").Should().BeNull();
        }
    }
}
