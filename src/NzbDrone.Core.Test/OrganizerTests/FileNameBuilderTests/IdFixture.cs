using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class IdFixture : CoreTest<FileNameBuilder>
    {
        private Newspaper _newspaper;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>
                      .CreateNew()
                      .With(s => s.Title = "Newspaper Title")
                      .With(s => s.ImdbId = "tt12345")
                      .With(s => s.TvdbId = 12345)
                      .With(s => s.TvRageId = 54321)
                      .Build();

            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [Test]
        public void should_add_imdb_id()
        {
            _namingConfig.NewspaperFolderFormat = "{Newspaper Title} ({ImdbId})";

            Subject.GetNewspaperFolder(_newspaper)
                   .Should().Be($"Newspaper Title ({_newspaper.ImdbId})");
        }

        [Test]
        public void should_add_tvdb_id()
        {
            _namingConfig.NewspaperFolderFormat = "{Newspaper Title} ({TvdbId})";

            Subject.GetNewspaperFolder(_newspaper)
                   .Should().Be($"Newspaper Title ({_newspaper.TvdbId})");
        }

        [Test]
        public void should_add_tvmaze_id()
        {
            _namingConfig.NewspaperFolderFormat = "{Newspaper Title} ({TvMazeId})";

            Subject.GetNewspaperFolder(_newspaper)
                   .Should().Be($"Newspaper Title ({_newspaper.TvMazeId})");
        }

        [Test]
        public void should_add_tmdb_id()
        {
            _namingConfig.NewspaperFolderFormat = "{Newspaper Title} ({TmdbId})";

            Subject.GetNewspaperFolder(_newspaper)
                .Should().Be($"Newspaper Title ({_newspaper.TmdbId})");
        }
    }
}
