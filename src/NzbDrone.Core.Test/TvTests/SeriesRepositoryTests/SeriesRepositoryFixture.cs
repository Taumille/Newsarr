using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.SeriesRepositoryTests
{
    [TestFixture]

    public class SeriesRepositoryFixture : DbTest<SeriesRepository, Series>
    {
        [Test]
        public void should_lazyload_quality_profile()
        {
            var profile = new QualityProfile
                {
                    Items = Qualities.QualityFixture.GetDefaultQualities(Quality.Bluray1080p, Quality.DVD, Quality.HDTV720p),

                    Cutoff = Quality.Bluray1080p.Id,
                    Name = "TestProfile"
                };

            Mocker.Resolve<QualityProfileRepository>().Insert(profile);

            var series = Builder<Series>.CreateNew().BuildNew();
            series.QualityProfileId = profile.Id;

            Subject.Insert(series);

            StoredModel.QualityProfile.Should().NotBeNull();
        }

        [Test]
        public void should_persist_newspaper_metadata()
        {
            var series = Builder<Series>.CreateNew().BuildNew();
            series.Issn = "0261-3077";
            series.IssnL = "0261-3077";
            series.PublicationInterval = PublicationIntervalType.Weekly;
            series.PublicationDays = new List<int> { 0, 6 };
            series.MetadataSource = SeriesMetadataSource.Wikidata;

            Subject.Insert(series);

            var stored = StoredModel;
            stored.Issn.Should().Be("0261-3077");
            stored.IssnL.Should().Be("0261-3077");
            stored.PublicationInterval.Should().Be(PublicationIntervalType.Weekly);
            stored.PublicationDays.Should().BeEquivalentTo(new[] { 0, 6 });
            stored.MetadataSource.Should().Be(SeriesMetadataSource.Wikidata);
        }

        [Test]
        public void should_find_by_issn()
        {
            var series = Builder<Series>.CreateNew().BuildNew();
            series.Issn = "0261-3077";

            Subject.Insert(series);

            Subject.FindByIssn("0261-3077").Should().NotBeNull();
            Subject.FindByIssn("9999-9999").Should().BeNull();
        }

        private void GivenSeries()
        {
            var series = Builder<Series>.CreateListOfSize(2)
                .All()
                .With(a => a.Id = 0)
                .TheFirst(1)
                .With(x => x.CleanTitle = "crown")
                .TheNext(1)
                .With(x => x.CleanTitle = "crownextralong")
                .BuildList();

            Subject.InsertMany(series);
        }

        [TestCase("crow")]
        [TestCase("rownc")]
        public void should_find_no_inexact_matches(string cleanTitle)
        {
            GivenSeries();

            var found = Subject.FindByTitleInexact(cleanTitle);
            found.Should().BeEmpty();
        }

        [TestCase("crowna")]
        [TestCase("acrown")]
        [TestCase("acrowna")]
        public void should_find_one_inexact_match(string cleanTitle)
        {
            GivenSeries();

            var found = Subject.FindByTitleInexact(cleanTitle);
            found.Should().HaveCount(1);
            found.First().CleanTitle.Should().Be("crown");
        }

        [TestCase("crownextralong")]
        [TestCase("crownextralonga")]
        [TestCase("acrownextralong")]
        [TestCase("acrownextralonga")]
        public void should_find_two_inexact_matches(string cleanTitle)
        {
            GivenSeries();

            var found = Subject.FindByTitleInexact(cleanTitle);
            found.Should().HaveCount(2);
            found.Select(x => x.CleanTitle).Should().BeEquivalentTo(new[] { "crown", "crownextralong" });
        }
    }
}
