using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Wikidata;
using NzbDrone.Core.MetadataSource.Wikidata.Resource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MetadataSource.Wikidata
{
    [TestFixture]
    public class WikidataProxyFixture : CoreTest<WikidataProxy>
    {
        private void Given(string fixture)
        {
            Mocker.StubJson<SparqlResponse>(ReadAllText($"Files/MetadataSource/Wikidata/{fixture}"));
        }

        [Test]
        public void should_map_daily_publication_by_qid()
        {
            Given("lookup_qid_guardian.json");

            var result = Subject.GetSeriesInfo(11148);

            var series = result.Item1;
            series.TvdbId.Should().Be(11148);
            series.MetadataSource.Should().Be(SeriesMetadataSource.Wikidata);
            series.Title.Should().Be("The Guardian");
            series.Issn.Should().Be("0261-3077");
            series.IssnL.Should().Be("0261-3077");
            series.PublicationInterval.Should().Be(PublicationIntervalType.Daily);
            series.Year.Should().Be(1821);
            series.Network.Should().Be("Guardian News and Media Ltd.");
            series.Ratings.Should().NotBeNull();
            series.Images.Should().ContainSingle();
            series.Images[0].RemoteUrl.Should().StartWith("https://");
            result.Item2.Should().BeEmpty();
        }

        [Test]
        public void should_map_weekly_publication_by_qid()
        {
            Given("lookup_qid_economist.json");

            var series = Subject.GetSeriesInfo(180089).Item1;

            series.Title.Should().Be("The Economist");
            series.Issn.Should().Be("0013-0613");
            series.PublicationInterval.Should().Be(PublicationIntervalType.Weekly);
        }

        [Test]
        public void should_request_raster_rendition_for_svg_logos()
        {
            // Wikidata logos are usually SVG, which the raster-only media-cover
            // pipeline cannot decode or display. The SVG is requested as a PNG
            // rendition from Commons instead.
            Given("lookup_qid_charlie_hebdo.json");

            var series = Subject.GetSeriesInfo(1043104).Item1;

            series.Images.Should().ContainSingle();
            series.Images[0].RemoteUrl.Should()
                .Be("https://commons.wikimedia.org/wiki/Special:FilePath/Charlie%20Hebdo%20logo.svg?width=1000");
        }

        [Test]
        public void should_leave_raster_logos_untouched()
        {
            Given("search_guardian.json");

            var results = Subject.SearchForNewSeries("The Guardian");
            var raster = results.Single(s => s.TvdbId == 3446306);

            raster.Images.Should().ContainSingle();
            raster.Images[0].RemoteUrl.Should()
                .Be("https://commons.wikimedia.org/wiki/Special:FilePath/The%20Guardian%20Weekly%20logo.jpg");
        }

        [Test]
        public void should_map_weekly_publication_day_from_interval_qualifier()
        {
            // Charlie Hebdo stores its day of week as a P2894 *qualifier* on the
            // P2896 (weekly) statement, not as a direct P2894 property.
            Given("lookup_qid_charlie_hebdo.json");

            var series = Subject.GetSeriesInfo(1043104).Item1;

            series.Title.Should().Be("Charlie Hebdo");
            series.PublicationInterval.Should().Be(PublicationIntervalType.Weekly);
            series.PublicationDays.Should().BeEquivalentTo(new[] { (int)DayOfWeek.Wednesday });
            series.OriginalLanguage.Should().Be(Language.French);
        }

        [Test]
        public void should_treat_daily_newspaper_without_interval_as_daily()
        {
            // Le Parisien carries no P2896 but is instance of "daily newspaper".
            Given("lookup_qid_daily_newspaper.json");

            var series = Subject.GetSeriesInfo(142348).Item1;

            series.Title.Should().Be("Le Parisien");
            series.PublicationInterval.Should().Be(PublicationIntervalType.Daily);
        }

        [Test]
        public void should_not_treat_other_newspapers_without_interval_as_daily()
        {
            // Paris Match is a newspaper/magazine but not a daily newspaper.
            Given("lookup_qid_newspaper_no_interval.json");

            var series = Subject.GetSeriesInfo(678095).Item1;

            series.Title.Should().Be("Paris Match");
            series.PublicationInterval.Should().Be(PublicationIntervalType.Unknown);
        }

        [Test]
        public void should_lookup_by_issn()
        {
            Given("lookup_issn_guardian.json");

            var results = Subject.SearchForNewSeries("issn:0261-3077");

            results.Should().Contain(s => s.TvdbId == 11148 && s.Title == "The Guardian");
        }

        [Test]
        public void should_lookup_by_qid_prefix()
        {
            Given("lookup_qid_guardian.json");

            var results = Subject.SearchForNewSeries("wd:Q11148");

            results.Should().ContainSingle();
            results[0].Title.Should().Be("The Guardian");
        }

        [Test]
        public void should_search_by_title()
        {
            Given("search_guardian.json");

            var results = Subject.SearchForNewSeries("The Guardian");

            results.Should().NotBeEmpty();
            results.Should().Contain(s => s.TvdbId == 11148);
        }

        [Test]
        public void should_return_empty_when_search_has_no_results()
        {
            Given("empty.json");

            Subject.SearchForNewSeries("issn:0000-0000").Should().BeEmpty();
        }

        [Test]
        public void should_throw_when_not_found()
        {
            Given("empty.json");

            Assert.Throws<SeriesNotFoundException>(() => Subject.GetSeriesInfo(99999999));
        }

        [Test]
        public void should_map_changing_intervals_with_qualifiers()
        {
            Given("lookup_qid_changing_interval.json");

            var series = Subject.GetSeriesInfo(999001).Item1;

            series.PublicationIntervals.Should().HaveCount(2);
            series.PublicationIntervals.Should().Contain(p =>
                p.Interval == PublicationIntervalType.Monthly &&
                p.Start.Value.Year == 2000 &&
                p.End.Value.Year == 2010);
            series.PublicationIntervals.Should().Contain(p =>
                p.Interval == PublicationIntervalType.Weekly &&
                p.Start.Value.Year == 2011 &&
                p.End == null);

            // The current interval is the one that applies today.
            series.PublicationInterval.Should().Be(PublicationIntervalType.Weekly);
        }

        [Test]
        public void should_return_existing_series_by_issn()
        {
            Given("lookup_issn_guardian.json");

            var existing = new Series { Id = 42, Issn = "0261-3077", MetadataSource = SeriesMetadataSource.Wikidata };
            Mocker.GetMock<ISeriesService>().Setup(s => s.FindByIssn("0261-3077")).Returns(existing);

            var results = Subject.SearchForNewSeries("issn:0261-3077");

            results.Should().Contain(existing);
        }

        [Test]
        public void should_return_fresh_metadata_on_refresh_even_when_series_exists()
        {
            // A refresh must return the freshly mapped Wikidata data, not the
            // stored series, otherwise interval/day changes upstream never apply.
            Given("lookup_qid_guardian.json");

            var existing = new Series
            {
                Id = 42,
                TvdbId = 11148,
                Issn = "0261-3077",
                Title = "Stale",
                MetadataSource = SeriesMetadataSource.Wikidata,
                PublicationInterval = PublicationIntervalType.Unknown
            };

            Mocker.GetMock<ISeriesService>().Setup(s => s.FindByIssn("0261-3077")).Returns(existing);
            Mocker.GetMock<ISeriesService>().Setup(s => s.FindByTvdbId(11148)).Returns(existing);

            var series = Subject.GetSeriesInfo(11148).Item1;

            series.Should().NotBeSameAs(existing);
            series.Title.Should().Be("The Guardian");
            series.PublicationInterval.Should().Be(PublicationIntervalType.Daily);
        }

        [Test]
        public void should_return_empty_for_other_id_lookups()
        {
            Subject.SearchForNewSeriesByImdbId("tt1234567").Should().BeEmpty();
            Subject.SearchForNewSeriesByTmdbId(123).Should().BeEmpty();
            Subject.SearchForNewSeriesByAniListId(123).Should().BeEmpty();
            Subject.SearchForNewSeriesByMyAnimeListId(123).Should().BeEmpty();
        }
    }
}
