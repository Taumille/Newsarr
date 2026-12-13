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
    public class AirDateSpecificationFixture : CoreTest<AirDateSpecification>
    {
        private RemoteIssue _remoteIssue;

        [SetUp]
        public void Setup()
        {
            _remoteIssue = new RemoteIssue
                           {
                               Newspaper = new Newspaper
                                        {
                                            Tags = new HashSet<int>()
                                        },
                               Issues = Builder<Issue>.CreateListOfSize(1)
                                   .All()
                                   .With(e => e.AirDateUtc = DateTime.UtcNow)
                                   .Build()
                                   .ToList(),
                               Release = new ReleaseInfo
                               {
                                   PublishDate = DateTime.UtcNow.AddDays(-1)
                               }
                           };
        }

        private void GivenSettings(bool airDateRestriction, int gracePeriod)
        {
            Mocker.GetMock<IReleaseProfileService>()
                .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                .Returns(new List<ReleaseProfile>
                {
                    new()
                    {
                        AirDateRestriction = airDateRestriction,
                        AirDateGracePeriod = gracePeriod
                    }
                });
        }

        [Test]
        public void should_be_true_if_profile_does_not_enforce_air_date_restriction()
        {
            GivenSettings(false, 0);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_is_after_air_date()
        {
            _remoteIssue.Issues.First().AirDateUtc = DateTime.UtcNow;
            _remoteIssue.Release.PublishDate = DateTime.UtcNow.AddDays(1);

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_with_grace_period_is_after_air_date()
        {
            _remoteIssue.Issues.First().AirDateUtc = DateTime.UtcNow;
            _remoteIssue.Release.PublishDate = DateTime.UtcNow.AddDays(1);

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_is_the_same_as_air_date()
        {
            var airDate = DateTime.UtcNow;
            _remoteIssue.Issues.First().AirDateUtc = airDate;
            _remoteIssue.Release.PublishDate = airDate;

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_if_air_date_is_null()
        {
            _remoteIssue.Issues.First().AirDateUtc = null;

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_release_date_is_before_air_date()
        {
            _remoteIssue.Issues.First().AirDateUtc = DateTime.UtcNow;
            _remoteIssue.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_true_if_release_date_is_within_grace_period()
        {
            _remoteIssue.Issues.First().AirDateUtc = DateTime.UtcNow;
            _remoteIssue.Release.PublishDate = DateTime.UtcNow.AddHours(-1);

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_if_release_date_with_grace_period_is_before_air_date()
        {
            _remoteIssue.Issues.First().AirDateUtc = DateTime.UtcNow;
            _remoteIssue.Release.PublishDate = DateTime.UtcNow.AddHours(-3);

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_release_date_is_after_air_date_and_grace_period_is_positive()
        {
            _remoteIssue.Issues.First().AirDateUtc = DateTime.UtcNow;
            _remoteIssue.Release.PublishDate = DateTime.UtcNow.AddHours(1);

            GivenSettings(true, 2);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_release_date_with_highest_grace_period_is_before_air_date()
        {
            _remoteIssue.Issues.First().AirDateUtc = DateTime.UtcNow;
            _remoteIssue.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

            Mocker.GetMock<IReleaseProfileService>()
                .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                .Returns(new List<ReleaseProfile>
                {
                    new()
                    {
                        AirDateRestriction = true,
                        AirDateGracePeriod = 0
                    },
                    new()
                    {
                        AirDateRestriction = true,
                        AirDateGracePeriod = -5
                    }
                });

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_one_release_profile_does_not_allow_grabbing_before_air_date()
        {
            _remoteIssue.Issues.First().AirDateUtc = DateTime.UtcNow;
            _remoteIssue.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

            Mocker.GetMock<IReleaseProfileService>()
                .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                .Returns(new List<ReleaseProfile>
                {
                    new()
                    {
                        AirDateRestriction = true,
                        AirDateGracePeriod = 0
                    },
                    new()
                    {
                        AirDateRestriction = false,
                        AirDateGracePeriod = 0
                    }
                });

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }
    }
}
