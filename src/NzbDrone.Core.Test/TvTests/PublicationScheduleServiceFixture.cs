using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class PublicationScheduleServiceFixture : CoreTest<PublicationScheduleService>
    {
        private Series GivenSeries(PublicationIntervalType interval, List<int> days = null)
        {
            return Builder<Series>.CreateNew()
                .With(s => s.PublicationInterval = interval)
                .With(s => s.PublicationDays = days ?? new List<int>())
                .With(s => s.FirstAired = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc))
                .With(s => s.Added = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc))
                .Build();
        }

        private List<Episode> Issues(PublicationIntervalType interval, string from, string to, List<int> days = null)
        {
            return Subject.GetIssues(GivenSeries(interval, days),
                                     DateTime.ParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                                     DateTime.ParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        [Test]
        public void should_generate_daily_issues()
        {
            var issues = Issues(PublicationIntervalType.Daily, "2026-01-01", "2026-01-07");

            issues.Should().HaveCount(7);
            issues.First().SeasonNumber.Should().Be(2026);
            issues.First().EpisodeNumber.Should().Be(1);
            issues.First().AirDate.Should().Be("2026-01-01");
            issues.First().AirDateUtc.Value.Kind.Should().Be(DateTimeKind.Utc);
        }

        [Test]
        public void should_treat_twice_daily_like_daily()
        {
            Issues(PublicationIntervalType.TwiceDaily, "2026-01-01", "2026-01-07").Should().HaveCount(7);
        }

        [Test]
        public void should_generate_weekly_issues_on_the_configured_day()
        {
            var issues = Issues(PublicationIntervalType.Weekly, "2026-01-01", "2026-01-31", new List<int> { (int)DayOfWeek.Monday });

            issues.Should().HaveCount(4);
            issues.Should().OnlyContain(i => i.AirDateUtc.Value.DayOfWeek == DayOfWeek.Monday);
        }

        [Test]
        public void should_prefer_configured_day_over_first_aired_weekday()
        {
            // Regression: Charlie Hebdo first aired on a Thursday (1970-01-01)
            // but is published on Wednesdays. The configured day must win over the
            // FirstAired-weekday fallback.
            var series = GivenSeries(PublicationIntervalType.Weekly, new List<int> { (int)DayOfWeek.Wednesday });
            series.FirstAired = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            var issues = Subject.GetIssues(series, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31));

            issues.Should().NotBeEmpty();
            issues.Should().OnlyContain(i => i.AirDateUtc.Value.DayOfWeek == DayOfWeek.Wednesday);
        }

        [Test]
        public void should_generate_biweekly_issues()
        {
            var issues = Issues(PublicationIntervalType.Biweekly, "2026-01-01", "2026-01-28", new List<int> { (int)DayOfWeek.Monday });

            issues.Should().HaveCount(2);
        }

        [Test]
        public void should_generate_monthly_issues()
        {
            var issues = Issues(PublicationIntervalType.Monthly, "2026-01-01", "2026-06-30");

            issues.Should().HaveCount(6);
            issues.Should().OnlyContain(i => i.AirDateUtc.Value.Day == 1);
        }

        [Test]
        public void should_generate_quarterly_issues()
        {
            var issues = Issues(PublicationIntervalType.Quarterly, "2026-01-01", "2026-12-31");

            issues.Should().HaveCount(4);
            issues.Select(i => i.AirDateUtc.Value.Month).Should().BeEquivalentTo(new[] { 1, 4, 7, 10 });
        }

        [Test]
        public void should_generate_semiannual_issues()
        {
            var issues = Issues(PublicationIntervalType.Semiannual, "2026-01-01", "2026-12-31");

            issues.Select(i => i.AirDateUtc.Value.Month).Should().BeEquivalentTo(new[] { 1, 7 });
        }

        [Test]
        public void should_generate_annual_issues()
        {
            var issues = Issues(PublicationIntervalType.Annual, "2024-01-01", "2026-12-31");

            issues.Select(i => i.SeasonNumber).Should().BeEquivalentTo(new[] { 2024, 2025, 2026 });
        }

        [Test]
        public void should_generate_nothing_for_unknown_interval()
        {
            Issues(PublicationIntervalType.Unknown, "2026-01-01", "2026-12-31").Should().BeEmpty();
        }

        [Test]
        public void should_use_stable_year_and_day_of_year_identity()
        {
            var first = Issues(PublicationIntervalType.Daily, "2026-01-01", "2026-12-31");
            var second = Issues(PublicationIntervalType.Daily, "2026-01-01", "2026-12-31");

            first.Select(i => (i.SeasonNumber, i.EpisodeNumber))
                 .Should().Equal(second.Select(i => (i.SeasonNumber, i.EpisodeNumber)));
            first.Select(i => i.EpisodeNumber).Should().OnlyHaveUniqueItems();
        }

        [Test]
        public void should_use_the_interval_applicable_to_each_date()
        {
            var series = GivenSeries(PublicationIntervalType.Weekly, new List<int> { (int)DayOfWeek.Monday });
            series.PublicationIntervals = new List<PublicationIntervalPeriod>
            {
                new PublicationIntervalPeriod { Interval = PublicationIntervalType.Monthly, Start = new DateTime(2026, 1, 1), End = new DateTime(2026, 6, 30) },
                new PublicationIntervalPeriod { Interval = PublicationIntervalType.Weekly, Start = new DateTime(2026, 7, 1), End = null }
            };

            var issues = Subject.GetIssues(series, new DateTime(2026, 1, 1), new DateTime(2026, 12, 31));

            var firstHalf = issues.Where(i => i.AirDateUtc.Value < new DateTime(2026, 7, 1)).ToList();
            var secondHalf = issues.Where(i => i.AirDateUtc.Value >= new DateTime(2026, 7, 1)).ToList();

            firstHalf.Should().HaveCount(6);
            firstHalf.Should().OnlyContain(i => i.AirDateUtc.Value.Day == 1);
            secondHalf.Should().HaveCount(26);
            secondHalf.Should().OnlyContain(i => i.AirDateUtc.Value.DayOfWeek == DayOfWeek.Monday);
            secondHalf.First().AirDate.Should().Be("2026-07-06");
        }

        [Test]
        public void should_derive_seasons_from_issue_years()
        {
            var issues = Issues(PublicationIntervalType.Annual, "2024-01-01", "2026-12-31");

            Subject.GetSeasons(issues).Select(s => s.SeasonNumber).Should().BeEquivalentTo(new[] { 2024, 2025, 2026 });
        }
    }
}
