using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Notifications.Xbmc;
using NzbDrone.Core.Notifications.Xbmc.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.NotificationTests.Xbmc.Json
{
    [TestFixture]
    public class GetNewspaperPathFixture : CoreTest<XbmcService>
    {
        private const int TVDB_ID = 5;
        private XbmcSettings _settings;
        private Newspaper _newspaper;
        private List<TvShow> _xbmcNewspaper;

        [SetUp]
        public void Setup()
        {
            _settings = Builder<XbmcSettings>.CreateNew()
                                             .Build();

            _xbmcNewspaper = Builder<TvShow>.CreateListOfSize(3)
                                         .All()
                                         .With(s => s.ImdbNumber = "0")
                                         .TheFirst(1)
                                         .With(s => s.ImdbNumber = TVDB_ID.ToString())
                                         .Build()
                                         .ToList();

            Mocker.GetMock<IXbmcJsonApiProxy>()
                  .Setup(s => s.GetNewspaper(_settings))
                  .Returns(_xbmcNewspaper);
        }

        private void GivenMatchingTvdbId()
        {
            _newspaper = new Newspaper
                          {
                              TvdbId = TVDB_ID,
                              Title = "TV Show"
                          };
        }

        private void GivenMatchingTitle()
        {
            _newspaper = new Newspaper
            {
                TvdbId = 1000,
                Title = _xbmcNewspaper.First().Label
            };
        }

        private void GivenMatchingNewspaper()
        {
            _newspaper = new Newspaper
            {
                TvdbId = 1000,
                Title = "Does not exist"
            };
        }

        [Test]
        public void should_return_null_when_newspaper_is_not_found()
        {
            GivenMatchingNewspaper();

            Subject.GetNewspaperPath(_settings, _newspaper).Should().BeNull();
        }

        [Test]
        public void should_return_path_when_tvdbId_matches()
        {
            GivenMatchingTvdbId();

            Subject.GetNewspaperPath(_settings, _newspaper).Should().Be(_xbmcNewspaper.First().File);
        }

        [Test]
        public void should_return_path_when_title_matches()
        {
            GivenMatchingTitle();

            Subject.GetNewspaperPath(_settings, _newspaper).Should().Be(_xbmcNewspaper.First().File);
        }

        [Test]
        public void should_not_throw_when_imdb_number_is_not_a_number()
        {
            GivenMatchingTvdbId();

            _xbmcNewspaper.ForEach(s => s.ImdbNumber = "tt12345");
            _xbmcNewspaper.Last().ImdbNumber = TVDB_ID.ToString();

            Mocker.GetMock<IXbmcJsonApiProxy>()
                  .Setup(s => s.GetNewspaper(_settings))
                  .Returns(_xbmcNewspaper);

            Subject.GetNewspaperPath(_settings, _newspaper).Should().NotBeNull();
        }
    }
}
