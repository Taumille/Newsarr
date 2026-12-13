using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.NewspaperStats;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.NewspaperStatsTests
{
    [TestFixture]
    public class NewspaperStatisticsFixture : DbTest<NewspaperStatisticsRepository, Newspaper>
    {
        private Newspaper _newspaper;
        private Issue _issue;
        private IssueFile _issueFile;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                        .With(s => s.Runtime = 30)
                                        .BuildNew();

            _newspaper.Id = Db.Insert(_newspaper).Id;

            _issue = Builder<Issue>.CreateNew()
                                          .With(e => e.IssueFileId = 0)
                                          .With(e => e.Monitored = false)
                                          .With(e => e.NewspaperId = _newspaper.Id)
                                          .With(e => e.AirDateUtc = DateTime.Today.AddDays(5))
                                          .BuildNew();

            _issueFile = Builder<IssueFile>.CreateNew()
                                           .With(e => e.NewspaperId = _newspaper.Id)
                                           .With(e => e.Quality = new QualityModel(Quality.HDTV720p))
                                           .With(e => e.Languages = new List<Language> { Language.English })
                                           .BuildNew();
        }

        private void GivenIssueWithFile()
        {
            _issue.IssueFileId = 1;
        }

        private void GivenOldIssue()
        {
            _issue.AirDateUtc = DateTime.Now.AddSeconds(-10);
        }

        private void GivenMonitoredIssue()
        {
            _issue.Monitored = true;
        }

        private void GivenIssue()
        {
            Db.Insert(_issue);
        }

        private void GivenIssueFile()
        {
            Db.Insert(_issueFile);
        }

        [Test]
        public void should_get_stats_for_newspaper()
        {
            GivenMonitoredIssue();
            GivenIssue();

            var stats = Subject.NewspaperStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextAiring.Should().BeCloseTo(_issue.AirDateUtc.Value, TimeSpan.FromMilliseconds(1000));
            stats.First().PreviousAiring.Should().NotHaveValue();
        }

        [Test]
        public void should_not_have_next_airing_for_issue_with_file()
        {
            GivenIssueWithFile();
            GivenIssue();

            var stats = Subject.NewspaperStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextAiring.Should().NotHaveValue();
        }

        [Test]
        public void should_have_previous_airing_for_old_issue_without_file_monitored()
        {
            GivenMonitoredIssue();
            GivenOldIssue();
            GivenIssue();

            var stats = Subject.NewspaperStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextAiring.Should().NotHaveValue();
            stats.First().PreviousAiring.Should().BeCloseTo(_issue.AirDateUtc.Value, TimeSpan.FromMilliseconds(1000));
        }

        [Test]
        public void should_not_have_previous_airing_for_old_issue_without_file_unmonitored()
        {
            GivenOldIssue();
            GivenIssue();

            var stats = Subject.NewspaperStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextAiring.Should().NotHaveValue();
            stats.First().PreviousAiring.Should().NotHaveValue();
        }

        [Test]
        public void should_not_include_unmonitored_issue_in_issue_count()
        {
            GivenIssue();

            var stats = Subject.NewspaperStatistics();

            stats.Should().HaveCount(1);
            stats.First().IssueCount.Should().Be(0);
        }

        [Test]
        public void should_include_unmonitored_issue_with_file_in_issue_count()
        {
            GivenIssueWithFile();
            GivenIssue();

            var stats = Subject.NewspaperStatistics();

            stats.Should().HaveCount(1);
            stats.First().IssueCount.Should().Be(1);
        }

        [Test]
        public void should_have_size_on_disk_of_zero_when_no_issue_file()
        {
            GivenIssue();

            var stats = Subject.NewspaperStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(0);
        }

        [Test]
        public void should_have_size_on_disk_when_issue_file_exists()
        {
            GivenIssueWithFile();
            GivenIssue();
            GivenIssueFile();

            var stats = Subject.NewspaperStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(_issueFile.Size);
        }

        [Test]
        public void should_not_duplicate_size_for_multi_issue_files()
        {
            GivenIssueWithFile();
            GivenIssue();
            GivenIssueFile();

            var issue2 = _issue.JsonClone();

            issue2.Id = 0;
            issue2.IssueNumber += 1;

            Db.Insert(issue2);

            var stats = Subject.NewspaperStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(_issueFile.Size);
        }
    }
}
