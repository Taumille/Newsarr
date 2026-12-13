using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueRepositoryTests
{
    [TestFixture]
    public class SetIssueMonitoredByNewspaperFixture : DbTest<IssueRepository, Issue>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Id = 0)
                                     .With(s => s.Runtime = 30)
                                     .With(s => s.Monitored = true)
                                     .Build();

            _newspaper.Id = Db.Insert(_newspaper).Id;
        }

        private Issue GivenIssue(int seasonNumber, int issueNumber, bool hasFile, DateTime? airDateUtc, bool monitored = false)
        {
            var issue = Builder<Issue>.CreateNew()
                                          .With(e => e.Id = 0)
                                          .With(e => e.NewspaperId = _newspaper.Id)
                                          .With(e => e.SeasonNumber = seasonNumber)
                                          .With(e => e.IssueNumber = issueNumber)
                                          .With(e => e.IssueFileId = hasFile ? 1 : 0)
                                          .With(e => e.AirDateUtc = airDateUtc)
                                          .With(e => e.Monitored = monitored)
                                          .Build();

            return Db.Insert(issue);
        }

        private Dictionary<int, bool> MonitoredByIssueId()
        {
            return Subject.GetIssues(_newspaper.Id).ToDictionary(e => e.Id, e => e.Monitored);
        }

        [Test]
        public void should_monitor_all_regular_issues_and_unmonitor_specials_for_all()
        {
            var special = GivenIssue(0, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var aired = GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var withFile = GivenIssue(2, 1, true, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.All, 1, 2);

            var monitored = MonitoredByIssueId();
            monitored[special.Id].Should().BeFalse();
            monitored[aired.Id].Should().BeTrue();
            monitored[withFile.Id].Should().BeTrue();
        }

        [Test]
        public void should_unmonitor_everything_for_none()
        {
            var special = GivenIssue(0, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regular = GivenIssue(1, 1, true, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.None, 1, 2);

            var monitored = MonitoredByIssueId();
            monitored[special.Id].Should().BeFalse();
            monitored[regular.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_issues_without_files_for_missing()
        {
            var missing = GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var existing = GivenIssue(1, 2, true, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.Missing, 1, 1);

            var monitored = MonitoredByIssueId();
            monitored[missing.Id].Should().BeTrue();
            monitored[existing.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_issues_with_files_for_existing()
        {
            var missing = GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var existing = GivenIssue(1, 2, true, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.Existing, 1, 1);

            var monitored = MonitoredByIssueId();
            monitored[missing.Id].Should().BeFalse();
            monitored[existing.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_future_and_tba_issues_for_future()
        {
            var aired = GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var future = GivenIssue(1, 2, false, DateTime.UtcNow.AddDays(7));
            var tba = GivenIssue(1, 3, false, null);

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.Future, 1, 1);

            var monitored = MonitoredByIssueId();
            monitored[aired.Id].Should().BeFalse();
            monitored[future.Id].Should().BeTrue();
            monitored[tba.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_issues_within_90_days_and_future_for_recent()
        {
            var old = GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-200), monitored: true);
            var recent = GivenIssue(1, 2, false, DateTime.UtcNow.AddDays(-5));
            var future = GivenIssue(1, 3, false, DateTime.UtcNow.AddDays(30));
            var tba = GivenIssue(1, 4, false, null);

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.Recent, 1, 1);

            var monitored = MonitoredByIssueId();
            monitored[old.Id].Should().BeFalse();
            monitored[recent.Id].Should().BeTrue();
            monitored[future.Id].Should().BeTrue();
            monitored[tba.Id].Should().BeTrue();
        }

        [Test]
        public void should_monitor_only_pilot_for_pilot()
        {
            var pilot = GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var other = GivenIssue(1, 2, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var laterSeason = GivenIssue(2, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.Pilot, 1, 2);

            var monitored = MonitoredByIssueId();
            monitored[pilot.Id].Should().BeTrue();
            monitored[other.Id].Should().BeFalse();
            monitored[laterSeason.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_first_season_for_first_season()
        {
            var firstSeason = GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-1));
            var secondSeason = GivenIssue(2, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.FirstSeason, 1, 2);

            var monitored = MonitoredByIssueId();
            monitored[firstSeason.Id].Should().BeTrue();
            monitored[secondSeason.Id].Should().BeFalse();
        }

        [Test]
        public void should_monitor_only_last_season_for_last_season()
        {
            var firstSeason = GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var lastSeason = GivenIssue(2, 1, false, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.LastSeason, 1, 2);

            var monitored = MonitoredByIssueId();
            monitored[firstSeason.Id].Should().BeFalse();
            monitored[lastSeason.Id].Should().BeTrue();
        }

        [Test]
        public void should_only_change_specials_for_monitor_specials()
        {
            var special = GivenIssue(0, 1, false, DateTime.UtcNow.AddDays(-1));
            var regularMonitored = GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regularUnmonitored = GivenIssue(1, 2, false, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.MonitorSpecials, 1, 1);

            var monitored = MonitoredByIssueId();
            monitored[special.Id].Should().BeTrue();

            monitored[regularMonitored.Id].Should().BeTrue();
            monitored[regularUnmonitored.Id].Should().BeFalse();
        }

        [Test]
        public void should_only_change_specials_for_unmonitor_specials()
        {
            var special = GivenIssue(0, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regularMonitored = GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-1), monitored: true);
            var regularUnmonitored = GivenIssue(1, 2, false, DateTime.UtcNow.AddDays(-1));

            Subject.SetMonitored(_newspaper.Id, MonitorTypes.UnmonitorSpecials, 1, 1);

            var monitored = MonitoredByIssueId();
            monitored[special.Id].Should().BeFalse();

            monitored[regularMonitored.Id].Should().BeTrue();
            monitored[regularUnmonitored.Id].Should().BeFalse();
        }

        [Test]
        public void should_return_distinct_season_numbers_with_monitored_issues()
        {
            GivenIssue(1, 1, false, DateTime.UtcNow.AddDays(-1));
            GivenIssue(1, 2, true, DateTime.UtcNow.AddDays(-1));
            GivenIssue(2, 1, false, DateTime.UtcNow.AddDays(-1));
            GivenIssue(3, 1, true, DateTime.UtcNow.AddDays(-1));

            var monitoredSeasons = Subject.SetMonitored(_newspaper.Id, MonitorTypes.Missing, 1, 3);

            monitoredSeasons.Should().BeEquivalentTo(new[] { 1, 2 });
        }
    }
}
