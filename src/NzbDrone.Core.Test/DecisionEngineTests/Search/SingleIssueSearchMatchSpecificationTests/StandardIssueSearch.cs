using System;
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
    public class StandardIssueSearch : TestBase<SingleIssueSearchMatchSpecification>
    {
        private readonly RemoteIssue _remoteIssue = new();
        private readonly SingleIssueSearchCriteria _searchCriteria = new();
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            _remoteIssue.ParsedIssueInfo = new ParsedIssueInfo
            {
                SeasonNumbers = [5],
                IssueNumbers = [1]
            };
            _remoteIssue.MappedSeasonNumber = 5;

            _searchCriteria.SeasonNumber = 5;
            _searchCriteria.IssueNumber = 1;
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
        }

        [Test]
        public void should_return_false_if_season_does_not_match()
        {
            _remoteIssue.ParsedIssueInfo.SeasonNumbers = [10];
            _remoteIssue.MappedSeasonNumber = 10;

            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_season_matches_after_scenemapping()
        {
            _remoteIssue.ParsedIssueInfo.SeasonNumbers = [10];
            _remoteIssue.MappedSeasonNumber = 5; // 10 -> 5 mapping
            _searchCriteria.SeasonNumber = 10; // searching by tvdb 5 = 10 scene

            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_season_does_not_match_after_scenemapping()
        {
            _remoteIssue.ParsedIssueInfo.SeasonNumbers = [10];
            _remoteIssue.MappedSeasonNumber = 6; // 9 -> 5 mapping
            _searchCriteria.SeasonNumber = 9; // searching by tvdb 5 = 9 scene

            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_full_season_result_for_single_issue_search()
        {
            _remoteIssue.ParsedIssueInfo.IssueNumbers = Array.Empty<int>();

            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_issue_number_does_not_match_search_criteria()
        {
            _remoteIssue.ParsedIssueInfo.IssueNumbers = [2];

            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_full_season_result_for_full_season_search()
        {
            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_as_full_season_if_searched_season_is_within_multi_season_pack_range()
        {
            _remoteIssue.ParsedIssueInfo.SeasonNumbers = [1, 2, 3, 4, 5];
            _remoteIssue.ParsedIssueInfo.IssueNumbers = [];
            _remoteIssue.ParsedIssueInfo.FullSeason = true;
            _searchCriteria.SeasonNumber = 3;

            var decision = Subject.IsSatisfiedBy(_remoteIssue, _information);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.FullSeason);
        }

        [Test]
        public void should_reject_as_wrong_season_if_searched_season_is_outside_multi_season_pack_range()
        {
            _remoteIssue.ParsedIssueInfo.SeasonNumbers = [1, 2, 3, 4, 5];
            _remoteIssue.ParsedIssueInfo.IssueNumbers = [];
            _remoteIssue.ParsedIssueInfo.FullSeason = true;
            _searchCriteria.SeasonNumber = 7;

            var decision = Subject.IsSatisfiedBy(_remoteIssue, _information);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.WrongSeason);
        }
    }
}
