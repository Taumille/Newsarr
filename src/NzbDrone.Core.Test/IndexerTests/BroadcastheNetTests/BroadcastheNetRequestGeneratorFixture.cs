using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.BroadcastheNet;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerTests.BroadcastheNetTests
{
    public class BroadcastheNetRequestGeneratorFixture : CoreTest<BroadcastheNetRequestGenerator>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void SetUp()
        {
            Subject.Settings = new BroadcastheNetSettings
            {
                BaseUrl = "https://api.broadcasthe.net/",
                ApiKey = "abc"
            };

            Subject.PageSize = 100;

            _newspaper = new Newspaper { TvdbId = 433335 };
        }

        private SingleIssueSearchCriteria SingleIssue(int seasonNumber, params int[] issueNumbers)
        {
            return new SingleIssueSearchCriteria
            {
                Newspaper = _newspaper,
                SceneTitles = new List<string> { "Newspaper Title" },
                SeasonNumber = seasonNumber,
                IssueNumber = issueNumbers.First(),
                Issues = issueNumbers
                    .Select(e => new Issue { SeasonNumber = seasonNumber, IssueNumber = e })
                    .ToList()
            };
        }

        private static List<string> QueriedNames(IndexerPageableRequestChain chain, int tier)
        {
            return chain.GetTier(tier)
                .Select(pageable => pageable.First().HttpRequest.ContentSummary)
                .ToList();
        }

        [Test]
        public void should_search_for_three_digit_issue_number_in_the_same_request()
        {
            var results = Subject.GetSearchRequests(SingleIssue(1, 99));

            results.Tiers.Should().Be(1);
            QueriedNames(results, 0).Should().HaveCount(1);
            QueriedNames(results, 0).First().Should().Contain(@"""Name"":""S01%E%99%""");
        }

        [TestCase(1, "S01%E%01%")]
        [TestCase(9, "S01%E%09%")]
        [TestCase(97, "S01%E%97%")]
        [TestCase(99, "S01%E%99%")]
        public void should_wildcard_issue_numbers_below_one_hundred(int issueNumber, string expected)
        {
            var results = Subject.GetSearchRequests(SingleIssue(1, issueNumber));

            results.Tiers.Should().Be(1);
            QueriedNames(results, 0).Should().HaveCount(1);
            QueriedNames(results, 0).First().Should().Contain($@"""Name"":""{expected}""");
        }

        [TestCase(100, "S01%E100%")]
        [TestCase(101, "S01%E101%")]
        [TestCase(999, "S01%E999%")]
        public void should_not_wildcard_issue_numbers_over_ninety_nine(int issueNumber, string expected)
        {
            var results = Subject.GetSearchRequests(SingleIssue(1, issueNumber));

            results.Tiers.Should().Be(1);
            QueriedNames(results, 0).Should().HaveCount(1);
            QueriedNames(results, 0).First().Should().Contain($@"""Name"":""{expected}""");
        }

        [Test]
        public void should_only_wildcard_the_issues_below_one_hundred_of_a_multi_issue_search()
        {
            var results = Subject.GetSearchRequests(SingleIssue(1, 99, 100));

            results.Tiers.Should().Be(1);
            QueriedNames(results, 0).Should().HaveCount(2);
            QueriedNames(results, 0)[0].Should().Contain(@"""Name"":""S01%E%99%""");
            QueriedNames(results, 0)[1].Should().Contain(@"""Name"":""S01%E100%""");
        }

        [Test]
        public void should_not_search_without_a_tvdb_or_tvrage_id()
        {
            _newspaper.TvdbId = 0;

            var results = Subject.GetSearchRequests(SingleIssue(1, 99));

            results.GetAllTiers().Should().BeEmpty();
        }

        [Test]
        public void should_not_change_season_search()
        {
            var criteria = new SeasonSearchCriteria
            {
                Newspaper = _newspaper,
                SceneTitles = new List<string> { "Newspaper Title" },
                SeasonNumber = 1,
                Issues = new List<Issue> { new Issue { SeasonNumber = 1, IssueNumber = 99 } }
            };

            var results = Subject.GetSearchRequests(criteria);

            results.Tiers.Should().Be(1);
            var names = QueriedNames(results, 0);
            names.Should().HaveCount(2);
            names[0].Should().Contain(@"""Name"":""Season 1%""");

            // the season wildcard already matches three digit issue numbers
            names[1].Should().Contain(@"""Name"":""S01E%""");
        }

        [Test]
        public void should_search_each_season_of_a_multi_season_search()
        {
            var criteria = new SeasonSearchCriteria
            {
                Newspaper = _newspaper,
                SceneTitles = new List<string> { "Newspaper Title" },
                SeasonNumber = 1,
                Issues = new List<Issue>
                {
                    new Issue { SeasonNumber = 1, IssueNumber = 1 },
                    new Issue { SeasonNumber = 2, IssueNumber = 1 }
                }
            };

            var names = QueriedNames(Subject.GetSearchRequests(criteria), 0);

            names.Should().HaveCount(4);
            names[0].Should().Contain(@"""Name"":""Season 1%""");
            names[1].Should().Contain(@"""Name"":""S01E%""");
            names[2].Should().Contain(@"""Name"":""Season 2%""");
            names[3].Should().Contain(@"""Name"":""S02E%""");
        }

        [TestCase(99, "S01E%99")]
        [TestCase(100, "S01E100")]
        public void should_search_for_three_digit_issue_number_for_anime(int issueNumber, string expected)
        {
            var criteria = new AnimeIssueSearchCriteria
            {
                Newspaper = _newspaper,
                SceneTitles = new List<string> { "Newspaper Title" },
                SeasonNumber = 1,
                IssueNumber = issueNumber,
                AbsoluteIssueNumber = issueNumber,
                Issues = new List<Issue> { new Issue { SeasonNumber = 1, IssueNumber = issueNumber } }
            };

            var results = Subject.GetSearchRequests(criteria);

            results.Tiers.Should().Be(1);
            QueriedNames(results, 0)[0].Should().Contain($@"""Name"":""{expected}""");
        }
    }
}
