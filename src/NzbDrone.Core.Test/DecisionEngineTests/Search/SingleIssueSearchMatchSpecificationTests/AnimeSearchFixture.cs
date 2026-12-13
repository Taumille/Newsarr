using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.Search;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests.Search.SingleIssueSearchMatchSpecificationTests
{
    [TestFixture]
    public class AnimeSearchFixture : TestBase<SingleIssueSearchMatchSpecification>
    {
        private RemoteIssue _remoteIssue = new();
        private AnimeIssueSearchCriteria _searchCriteria = new();
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            _remoteIssue.ParsedIssueInfo = new ParsedIssueInfo();
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
        }

        [Test]
        public void should_return_false_if_full_season_result_for_single_issue_search()
        {
            _remoteIssue.ParsedIssueInfo.FullSeason = true;

            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_not_a_full_season_result()
        {
            _remoteIssue.ParsedIssueInfo.FullSeason = false;

            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_full_season_result_for_full_season_search()
        {
            _remoteIssue.ParsedIssueInfo.FullSeason = true;
            _searchCriteria.IsSeasonSearch = true;

            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeTrue();
        }
    }
}
