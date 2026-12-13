using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.NewznabTests
{
    public class NewznabRequestGeneratorFixture : CoreTest<NewznabRequestGenerator>
    {
        private DailyIssueSearchCriteria _dailyIssueSearchCriteria;
        private NewznabCapabilities _capabilities;

        [SetUp]
        public void SetUp()
        {
            Subject.Definition = new IndexerDefinition
            {
                Name = "Newznab"
            };

            Subject.Settings = new NewznabSettings()
            {
                BaseUrl = "http://127.0.0.1:1234/",
                Categories = new[] { 1, 2 },
                AnimeCategories = new[] { 3, 4 },
                ApiKey = "abcd",
            };

            _dailyIssueSearchCriteria = new DailyIssueSearchCriteria
            {
                Newspaper = new Tv.Newspaper { TvdbId = 20 },
                SceneTitles = new List<string> { "Monkey Island" },
                AirDate = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc)
            };

            _capabilities = new NewznabCapabilities();

            Mocker.GetMock<INewznabCapabilitiesProvider>()
                .Setup(v => v.GetCapabilities(It.IsAny<NewznabSettings>()))
                .Returns(_capabilities);
        }

        [Test]
        public void should_use_all_categories_for_feed()
        {
            var results = Subject.GetRecentRequests();

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.Query.Should().Contain("&cat=1,2,3,4&");
        }

        [Test]
        public void should_not_have_duplicate_categories()
        {
            Subject.Settings.Categories = new[] { 1, 2, 3 };

            var results = Subject.GetRecentRequests();

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("&cat=1,2,3,4&");
        }

        [Test]
        public void should_search_daily_issue_by_title_and_date()
        {
            var results = Subject.GetSearchRequests(_dailyIssueSearchCriteria);

            results.GetAllTiers().Should().HaveCount(1);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("?t=search&");
            page.Url.Query.Should().Contain("q=Monkey%20Island+2026-01-15");
        }

        [Test]
        public void should_not_use_season_or_ep_or_ids_for_daily_issue_search()
        {
            var results = Subject.GetSearchRequests(_dailyIssueSearchCriteria);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().NotContain("season=");
            page.Url.FullUri.Should().NotContain("ep=");
            page.Url.FullUri.Should().NotContain("tvdbid=");
        }

        [Test]
        public void should_search_daily_issue_via_tvsearch_q_when_generic_search_unsupported()
        {
            _capabilities.SupportedSearchParameters = null;
            _capabilities.SupportedTvSearchParameters = new[] { "q" };

            var results = Subject.GetSearchRequests(_dailyIssueSearchCriteria);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("?t=tvsearch&");
            page.Url.Query.Should().Contain("q=Monkey%20Island+2026-01-15");
        }

        [Test]
        public void should_search_daily_issue_by_title_when_query_unsupported()
        {
            _capabilities.SupportedSearchParameters = null;
            _capabilities.SupportedTvSearchParameters = new[] { "title" };

            var results = Subject.GetSearchRequests(_dailyIssueSearchCriteria);

            var page = results.GetAllTiers().First().First();

            page.Url.FullUri.Should().Contain("?t=tvsearch&");
            page.Url.Query.Should().Contain("title=Monkey%20Island%202026-01-15");
        }

        [Test]
        public void should_not_search_daily_issue_when_no_text_search_supported()
        {
            _capabilities.SupportedSearchParameters = null;
            _capabilities.SupportedTvSearchParameters = new[] { "tvdbid", "rid" };

            var results = Subject.GetSearchRequests(_dailyIssueSearchCriteria);

            results.GetAllTiers().Should().BeEmpty();
        }
    }
}
