using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.HDBits;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerTests.HDBitsTests
{
    public class HDBitsRequestGeneratorFixture : CoreTest<HDBitsRequestGenerator>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void SetUp()
        {
            Subject.Settings = new HDBitsSettings
            {
                BaseUrl = "https://hdbits.org/",
                ApiKey = "abc"
            };

            _newspaper = new Newspaper { TvdbId = 433335 };
        }

        private SingleIssueSearchCriteria SingleIssue(int seasonNumber, params int[] issueNumbers)
        {
            return new SingleIssueSearchCriteria
            {
                Newspaper = _newspaper,
                SceneTitles = ["Newspaper Title"],
                SeasonNumber = seasonNumber,
                IssueNumber = issueNumbers.First(),
                Issues = issueNumbers
                    .Select(e => new Issue { IssueNumber = e })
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
        public void should_not_search_without_a_tvdb_id()
        {
            _newspaper.TvdbId = 0;

            var results = Subject.GetSearchRequests(SingleIssue(1, 1));

            results.GetAllTiers().Should().BeEmpty();
        }
    }
}
