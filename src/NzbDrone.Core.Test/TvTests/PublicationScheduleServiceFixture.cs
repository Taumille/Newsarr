using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class PublicationScheduleServiceFixture : CoreTest<PublicationScheduleService>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = new Newspaper
            {
                Id = 1,
                Title = "The Guardian",
                PublicationInterval = PublicationIntervalType.Daily
            };
        }

        [Test]
        public void should_generate_a_daily_issue_for_every_day()
        {
            var issues = Subject.GetIssues(_newspaper, new DateTime(2024, 1, 1), new DateTime(2024, 1, 7));

            issues.Should().HaveCount(7);
            issues.First().SeasonNumber.Should().Be(2024);
            issues.First().IssueNumber.Should().Be(1);
            issues.First().AirDate.Should().Be("2024-01-01");
            issues.First().AirDateUtc.Value.Kind.Should().Be(DateTimeKind.Utc);
            issues.Last().AirDate.Should().Be("2024-01-07");
            issues.Should().OnlyContain(i => i.Monitored);
        }

        [Test]
        public void should_generate_weekly_issues_on_the_configured_day()
        {
            _newspaper.PublicationInterval = PublicationIntervalType.Weekly;
            _newspaper.PublicationDays = new List<int> { (int)DayOfWeek.Sunday };

            var issues = Subject.GetIssues(_newspaper, new DateTime(2024, 1, 1), new DateTime(2024, 1, 28));

            issues.Should().HaveCount(4);
            issues.Should().OnlyContain(i => i.AirDateUtc.Value.DayOfWeek == DayOfWeek.Sunday);
        }

        [Test]
        public void should_fall_back_to_first_aired_weekday_when_no_days_configured()
        {
            _newspaper.PublicationInterval = PublicationIntervalType.Weekly;
            _newspaper.FirstAired = new DateTime(2024, 1, 3); // Wednesday

            var issues = Subject.GetIssues(_newspaper, new DateTime(2024, 1, 1), new DateTime(2024, 1, 31));

            issues.Should().HaveCount(5);
            issues.Should().OnlyContain(i => i.AirDateUtc.Value.DayOfWeek == DayOfWeek.Wednesday);
        }

        [Test]
        public void should_generate_monthly_issues_on_the_first()
        {
            _newspaper.PublicationInterval = PublicationIntervalType.Monthly;

            var issues = Subject.GetIssues(_newspaper, new DateTime(2024, 1, 1), new DateTime(2024, 12, 31));

            issues.Should().HaveCount(12);
            issues.Should().OnlyContain(i => i.AirDateUtc.Value.Day == 1);
        }

        [Test]
        public void should_derive_seasons_from_issue_years()
        {
            var issues = Subject.GetIssues(_newspaper, new DateTime(2023, 12, 30), new DateTime(2024, 1, 2));

            var seasons = Subject.GetSeasons(issues);

            seasons.Select(s => s.SeasonNumber).Should().Equal(2023, 2024);
        }

        [Test]
        public void should_not_generate_issues_for_unknown_interval()
        {
            _newspaper.PublicationInterval = PublicationIntervalType.Unknown;

            Subject.GetIssues(_newspaper, new DateTime(2024, 1, 1), new DateTime(2024, 1, 31)).Should().BeEmpty();
        }
    }
}
