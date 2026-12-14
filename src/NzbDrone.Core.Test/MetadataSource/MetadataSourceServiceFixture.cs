using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class MetadataSourceServiceFixture : CoreTest<MetadataSourceService>
    {
        private Mock<ISeriesInfoProvider> _tvdbInfo;
        private Mock<ISeriesInfoProvider> _wikidataInfo;
        private Mock<INewSeriesSearchProvider> _tvdbSearch;
        private Mock<INewSeriesSearchProvider> _wikidataSearch;

        [SetUp]
        public void Setup()
        {
            _tvdbInfo = new Mock<ISeriesInfoProvider>();
            _tvdbInfo.SetupGet(p => p.Source).Returns(SeriesMetadataSource.Tvdb);

            _wikidataInfo = new Mock<ISeriesInfoProvider>();
            _wikidataInfo.SetupGet(p => p.Source).Returns(SeriesMetadataSource.Wikidata);

            _tvdbSearch = new Mock<INewSeriesSearchProvider>();
            _tvdbSearch.SetupGet(p => p.Source).Returns(SeriesMetadataSource.Tvdb);
            _tvdbSearch.Setup(p => p.SearchForNewSeries(It.IsAny<string>())).Returns(new List<Series> { new Series { Title = "TVDB" } });

            _wikidataSearch = new Mock<INewSeriesSearchProvider>();
            _wikidataSearch.SetupGet(p => p.Source).Returns(SeriesMetadataSource.Wikidata);
            _wikidataSearch.Setup(p => p.SearchForNewSeries(It.IsAny<string>())).Returns(new List<Series> { new Series { Title = "Wikidata" } });
            _wikidataSearch.Setup(p => p.SearchForNewSeriesByImdbId(It.IsAny<string>())).Returns(new List<Series>());

            Mocker.SetConstant<IEnumerable<ISeriesInfoProvider>>(new[] { _tvdbInfo.Object, _wikidataInfo.Object });
            Mocker.SetConstant<IEnumerable<INewSeriesSearchProvider>>(new[] { _tvdbSearch.Object, _wikidataSearch.Object });
        }

        [Test]
        public void should_route_get_series_info_by_source()
        {
            Subject.GetSeriesInfo(123, SeriesMetadataSource.Wikidata);

            _wikidataInfo.Verify(p => p.GetSeriesInfo(123), Times.Once());
            _tvdbInfo.Verify(p => p.GetSeriesInfo(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_default_get_series_info_to_wikidata()
        {
            Subject.GetSeriesInfo(123);

            _wikidataInfo.Verify(p => p.GetSeriesInfo(123), Times.Once());
            _tvdbInfo.Verify(p => p.GetSeriesInfo(It.IsAny<int>()), Times.Never());
        }

        [TestCase("issn:0261-3077")]
        [TestCase("wd:Q11148")]
        [TestCase("qid:11148")]
        [TestCase("The Guardian")]
        public void should_route_search_to_wikidata(string term)
        {
            var result = Subject.SearchForNewSeries(term);

            result.Should().ContainSingle().Which.Title.Should().Be("Wikidata");
            _wikidataSearch.Verify(p => p.SearchForNewSeries(term), Times.Once());
            _tvdbSearch.Verify(p => p.SearchForNewSeries(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_return_empty_when_other_id_search_is_unsupported()
        {
            Subject.SearchForNewSeriesByImdbId("tt1234567").Should().BeEmpty();
        }
    }
}
