using System;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Wikidata;
using NzbDrone.Core.MetadataSource.Wikidata.Resource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MetadataSource.Wikidata
{
    [TestFixture]
    public class WikidataProxyFixture : CoreTest<WikidataProxy>
    {
        private const string DailyResponse = @"{
  ""results"": {
    ""bindings"": [
      {
        ""item"": { ""type"": ""uri"", ""value"": ""http://www.wikidata.org/entity/Q11148"" },
        ""itemLabel"": { ""type"": ""literal"", ""value"": ""The Guardian"", ""xml:lang"": ""en"" },
        ""issn"": { ""type"": ""literal"", ""value"": ""0261-3077"" },
        ""issnL"": { ""type"": ""literal"", ""value"": ""0261-3077"" },
        ""inception"": { ""type"": ""literal"", ""value"": ""1821-05-05T00:00:00Z"", ""datatype"": ""http://www.w3.org/2001/XMLSchema#dateTime"" },
        ""intervalAmount"": { ""type"": ""literal"", ""value"": ""+1"" },
        ""intervalUnit"": { ""type"": ""uri"", ""value"": ""http://www.wikidata.org/entity/Q573"" },
        ""logo"": { ""type"": ""literal"", ""value"": ""The Guardian.svg"" },
        ""countryLabel"": { ""type"": ""literal"", ""value"": ""United Kingdom"", ""xml:lang"": ""en"" },
        ""publisherLabel"": { ""type"": ""literal"", ""value"": ""Guardian Media Group"", ""xml:lang"": ""en"" }
      }
    ]
  }
}";

        private const string WeeklyResponse = @"{
  ""results"": {
    ""bindings"": [
      {
        ""item"": { ""type"": ""uri"", ""value"": ""http://www.wikidata.org/entity/Q221986"" },
        ""itemLabel"": { ""type"": ""literal"", ""value"": ""The Sunday Times"", ""xml:lang"": ""en"" },
        ""issn"": { ""type"": ""literal"", ""value"": ""0956-1382"" },
        ""intervalAmount"": { ""type"": ""literal"", ""value"": ""+1"" },
        ""intervalUnit"": { ""type"": ""uri"", ""value"": ""http://www.wikidata.org/entity/Q23387"" },
        ""dow"": { ""type"": ""uri"", ""value"": ""http://www.wikidata.org/entity/Q132"" }
      }
    ]
  }
}";

        private const string EmptyResponse = @"{ ""results"": { ""bindings"": [] } }";

        private void GivenResponse(string json)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Get<SparqlResponse>(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(request => new HttpResponse<SparqlResponse>(new HttpResponse(request, new HttpHeader(), Encoding.UTF8.GetBytes(json))));
        }

        [Test]
        public void should_map_daily_newspaper_details()
        {
            GivenResponse(DailyResponse);

            var result = Subject.GetSeriesInfo(11148, Language.English, "official");

            var series = result.Item1;
            series.TvdbId.Should().Be(11148);
            series.Title.Should().Be("The Guardian");
            series.Issn.Should().Be("0261-3077");
            series.IssnL.Should().Be("0261-3077");
            series.PublicationInterval.Should().Be(PublicationIntervalType.Daily);
            series.Year.Should().Be(1821);
            series.Network.Should().Be("Guardian Media Group");
            series.OriginalCountry.Should().Be("United Kingdom");
            series.Images.Should().ContainSingle();
            series.SeriesType.Should().Be(SeriesTypes.Daily);
            result.Item2.Should().BeEmpty();
        }

        [Test]
        public void should_map_weekly_publication_day()
        {
            GivenResponse(WeeklyResponse);

            var series = Subject.GetSeriesInfo(221986, Language.English, "official").Item1;

            series.PublicationInterval.Should().Be(PublicationIntervalType.Weekly);
            series.PublicationDays.Should().ContainSingle().Which.Should().Be((int)DayOfWeek.Sunday);
        }

        [Test]
        public void should_lookup_by_issn()
        {
            GivenResponse(DailyResponse);

            var result = Subject.SearchForNewSeries("issn:0261-3077", Language.English);

            result.Should().ContainSingle();
            result[0].Title.Should().Be("The Guardian");
        }

        [Test]
        public void should_search_by_title()
        {
            GivenResponse(DailyResponse);

            var result = Subject.SearchForNewSeries("The Guardian", Language.English);

            result.Should().ContainSingle();
            result[0].Title.Should().Be("The Guardian");
        }

        [Test]
        public void should_return_empty_when_search_has_no_results()
        {
            GivenResponse(EmptyResponse);

            Subject.SearchForNewSeries("Nonexistent Newspaper", Language.English).Should().BeEmpty();
        }

        [Test]
        public void should_throw_when_series_is_not_found()
        {
            GivenResponse(EmptyResponse);

            Assert.Throws<SeriesNotFoundException>(() => Subject.GetSeriesInfo(99999999, Language.English, "official"));
        }

        [Test]
        public void should_return_empty_for_imdb_and_other_id_lookups()
        {
            Subject.SearchForNewSeriesByImdbId("tt1234567", Language.English).Should().BeEmpty();
            Subject.SearchForNewSeriesByTmdbId(123, Language.English).Should().BeEmpty();
            Subject.SearchForNewSeriesByAniListId(123, Language.English).Should().BeEmpty();
            Subject.SearchForNewSeriesByMyAnimeListId(123, Language.English).Should().BeEmpty();
        }
    }
}
