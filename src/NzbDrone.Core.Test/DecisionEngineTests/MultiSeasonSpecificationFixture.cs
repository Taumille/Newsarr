using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class MultiSeasonSpecificationFixture : CoreTest<MultiSeasonSpecification>
    {
        private RemoteIssue _remoteIssue;

        [SetUp]
        public void Setup()
        {
            var newspaper = Builder<Newspaper>.CreateNew().With(s => s.Id = 1234).Build();
            _remoteIssue = new RemoteIssue
            {
                ParsedIssueInfo = new ParsedIssueInfo
                {
                    FullSeason = true,
                    SeasonNumbers = [1, 2, 3, 4, 5]
                },
                Issues = Builder<Issue>.CreateListOfSize(3)
                                           .All()
                                           .With(s => s.NewspaperId = newspaper.Id)
                                           .BuildList(),
                Newspaper = newspaper,
                Release = new ReleaseInfo
                {
                    Title = "Newspaper.Title.S01-05.720p.BluRay.X264-RlsGrp"
                }
            };
        }

        [Test]
        public void should_return_true_if_is_not_a_multi_season_release()
        {
            _remoteIssue.ParsedIssueInfo.SeasonNumbers = [1];
            _remoteIssue.Issues.Last().AirDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_is_a_multi_season_release()
        {
            var decision = Subject.IsSatisfiedBy(_remoteIssue, new());

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.MultiSeason);
        }

        [Test]
        public void should_return_false_if_is_a_multi_season_release_in_interactive_search()
        {
            var information = new ReleaseDecisionInformation(false, new SeasonSearchCriteria { SeasonNumber = 3, InteractiveSearch = true });

            Subject.IsSatisfiedBy(_remoteIssue, information).Accepted.Should().BeFalse();
        }
    }
}
