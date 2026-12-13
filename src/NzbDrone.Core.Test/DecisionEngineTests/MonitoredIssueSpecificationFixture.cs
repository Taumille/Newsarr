using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class MonitoredIssueSpecificationFixture : CoreTest<MonitoredIssueSpecification>
    {
        private MonitoredIssueSpecification _monitoredIssueSpecification;

        private RemoteIssue _parseResultMulti;
        private RemoteIssue _parseResultSingle;
        private Newspaper _fakeNewspaper;
        private Issue _firstIssue;
        private Issue _secondIssue;

        [SetUp]
        public void Setup()
        {
            _monitoredIssueSpecification = Mocker.Resolve<MonitoredIssueSpecification>();

            _fakeNewspaper = Builder<Newspaper>.CreateNew()
                .With(c => c.Monitored = true)
                .Build();

            _firstIssue = new Issue { Monitored = true };
            _secondIssue = new Issue { Monitored = true };

            var singleIssueList = new List<Issue> { _firstIssue };
            var doubleIssueList = new List<Issue> { _firstIssue, _secondIssue };

            _parseResultMulti = new RemoteIssue
            {
                Newspaper = _fakeNewspaper,
                Issues = doubleIssueList
            };

            _parseResultSingle = new RemoteIssue
            {
                Newspaper = _fakeNewspaper,
                Issues = singleIssueList
            };
        }

        private void WithFirstIssueUnmonitored()
        {
            _firstIssue.Monitored = false;
        }

        private void WithSecondIssueUnmonitored()
        {
            _secondIssue.Monitored = false;
        }

        [Test]
        public void setup_should_return_monitored_issue_should_return_true()
        {
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void not_monitored_newspaper_should_be_skipped()
        {
            _fakeNewspaper.Monitored = false;
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_issue_not_monitored_should_return_false()
        {
            WithFirstIssueUnmonitored();
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void both_issues_not_monitored_should_return_false()
        {
            WithFirstIssueUnmonitored();
            WithSecondIssueUnmonitored();
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_first_issue_not_monitored_should_return_false()
        {
            WithFirstIssueUnmonitored();
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_second_issue_not_monitored_should_return_false()
        {
            WithSecondIssueUnmonitored();
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_for_single_issue_search()
        {
            _fakeNewspaper.Monitored = false;
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleIssueSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_issue_is_monitored_for_season_search()
        {
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleIssueSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_issue_is_not_monitored_for_season_search()
        {
            WithFirstIssueUnmonitored();
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleIssueSearchCriteria { MonitoredIssuesOnly = true })).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_issue_is_not_monitored_and_monitoredIssuesOnly_flag_is_false()
        {
            WithFirstIssueUnmonitored();
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleIssueSearchCriteria { MonitoredIssuesOnly = false })).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_issue_is_not_monitored_and_monitoredIssuesOnly_flag_is_true()
        {
            WithFirstIssueUnmonitored();
            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleIssueSearchCriteria { MonitoredIssuesOnly = true })).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_all_issues_are_not_monitored_for_season_pack_release()
        {
            WithSecondIssueUnmonitored();
            _parseResultMulti.ParsedIssueInfo = new ParsedIssueInfo
                                                  {
                                                    FullSeason = true
                                                  };

            _monitoredIssueSpecification.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }
    }
}
