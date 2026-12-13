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
                IssueNumbers = [1]
            };

            _searchCriteria.IssueNumber = 1;
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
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
        public void should_return_true_if_issue_number_matches()
        {
            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeTrue();
        }
    }
}
