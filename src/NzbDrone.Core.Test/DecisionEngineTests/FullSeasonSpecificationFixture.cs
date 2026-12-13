using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Releases;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class FullSeasonSpecificationFixture : CoreTest<FullSeasonSpecification>
    {
        private RemoteIssue _remoteIssue;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IReleaseProfileService>()
                  .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                  .Returns(new List<ReleaseProfile>());

            var show = Builder<Newspaper>.CreateNew().With(s => s.Id = 1234).Build();
            _remoteIssue = new RemoteIssue
            {
                ParsedIssueInfo = new ParsedIssueInfo
                {
                    FullSeason = true
                },
                Issues = Builder<Issue>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.AirDateUtc = DateTime.UtcNow.AddDays(-8))
                                           .With(s => s.NewspaperId = show.Id)
                                           .BuildList(),
                Newspaper = show,
                Release = new ReleaseInfo
                {
                    Title = "Newspaper.Title.S01.720p.BluRay.X264-RlsGrp"
                }
            };
        }

        [Test]
        public void should_return_true_if_is_not_a_full_season()
        {
            _remoteIssue.ParsedIssueInfo.FullSeason = false;
            _remoteIssue.Issues.Last().AirDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_all_issues_have_aired()
        {
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_all_issues_will_have_aired_in_the_next_24_hours()
        {
            _remoteIssue.Issues.Last().AirDateUtc = DateTime.UtcNow.AddHours(23);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_one_issue_has_not_aired()
        {
            _remoteIssue.Issues.Last().AirDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_an_issue_does_not_have_an_air_date()
        {
            _remoteIssue.Issues.Last().AirDateUtc = null;
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_one_issue_has_not_aired_and_release_profile_allows_it()
        {
            Mocker.GetMock<IReleaseProfileService>()
                  .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                  .Returns(new List<ReleaseProfile>
                  {
                      new()
                      {
                          AllowSeasonPackWithoutAllIssuesAired = true
                      }
                  });

            _remoteIssue.Issues.Last().AirDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_one_release_profile_does_not_allow_it()
        {
            Mocker.GetMock<IReleaseProfileService>()
                  .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                  .Returns(new List<ReleaseProfile>
                  {
                      new()
                      {
                          AllowSeasonPackWithoutAllIssuesAired = true
                      },
                      new()
                      {
                          AllowSeasonPackWithoutAllIssuesAired = false
                      }
                  });

            _remoteIssue.Issues.Last().AirDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }
    }
}
