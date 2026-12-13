using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueMonitoredServiceTests
{
    [TestFixture]
    public class LegacySetIssueMontitoredFixture : CoreTest<IssueMonitoredService>
    {
        private Newspaper _newspaper;
        private List<Issue> _issues;

        [SetUp]
        public void Setup()
        {
            var seasons = 4;

            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Seasons = Builder<Season>.CreateListOfSize(seasons)
                                                                           .All()
                                                                           .With(n => n.Monitored = true)
                                                                           .Build()
                                                                           .ToList())
                                     .Build();

            _issues = Builder<Issue>.CreateListOfSize(seasons)
                                        .All()
                                        .With(e => e.Monitored = true)
                                        .With(e => e.AirDateUtc = DateTime.UtcNow.AddDays(-7))

                                        // Missing
                                        .TheFirst(1)
                                        .With(e => e.IssueFileId = 0)

                                        // Has File
                                        .TheNext(1)
                                        .With(e => e.IssueFileId = 1)

                                         // Future
                                        .TheNext(1)
                                        .With(e => e.IssueFileId = 0)
                                        .With(e => e.AirDateUtc = DateTime.UtcNow.AddDays(7))

                                        // Future/TBA
                                        .TheNext(1)
                                        .With(e => e.IssueFileId = 0)
                                        .With(e => e.AirDateUtc = null)
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(It.IsAny<int>()))
                  .Returns(_issues);
        }

        private void GivenSpecials()
        {
            foreach (var issue in _issues)
            {
                issue.SeasonNumber = 0;
            }

            _newspaper.Seasons = new List<Season> { new Season { Monitored = false, SeasonNumber = 0 } };
        }

        [Test]
        public void should_be_able_to_monitor_newspaper_without_changing_issues()
        {
            Subject.SetIssueMonitoredStatus(_newspaper, null);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.IsAny<Newspaper>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.UpdateIssues(It.IsAny<List<Issue>>()), Times.Never());
        }

        [Test]
        public void should_be_able_to_monitor_all_issues()
        {
            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.UpdateIssues(It.Is<List<Issue>>(l => l.All(e => e.Monitored))));
        }

        [Test]
        public void should_be_able_to_monitor_missing_issues_only()
        {
            var monitoringOptions = new MonitoringOptions
                                    {
                                        IgnoreIssuesWithFiles = true,
                                        IgnoreIssuesWithoutFiles = false
                                    };

            Subject.SetIssueMonitoredStatus(_newspaper, monitoringOptions);

            VerifyMonitored(e => !e.HasFile);
            VerifyNotMonitored(e => e.HasFile);
        }

        [Test]
        public void should_be_able_to_monitor_new_issues_only()
        {
            var monitoringOptions = new MonitoringOptions
            {
                IgnoreIssuesWithFiles = true,
                IgnoreIssuesWithoutFiles = true
            };

            Subject.SetIssueMonitoredStatus(_newspaper, monitoringOptions);

            VerifyMonitored(e => e.AirDateUtc.HasValue && e.AirDateUtc.Value.After(DateTime.UtcNow));
            VerifyMonitored(e => !e.AirDateUtc.HasValue);
            VerifyNotMonitored(e => e.AirDateUtc.HasValue && e.AirDateUtc.Value.Before(DateTime.UtcNow));
        }

        [Test]
        public void should_not_monitor_missing_specials()
        {
            GivenSpecials();

            var monitoringOptions = new MonitoringOptions
            {
                IgnoreIssuesWithFiles = true,
                IgnoreIssuesWithoutFiles = false
            };

            Subject.SetIssueMonitoredStatus(_newspaper, monitoringOptions);

            VerifyNotMonitored(e => e.SeasonNumber == 0);
        }

        [Test]
        public void should_not_monitor_new_specials()
        {
            GivenSpecials();

            var monitoringOptions = new MonitoringOptions
            {
                IgnoreIssuesWithFiles = true,
                IgnoreIssuesWithoutFiles = true
            };

            Subject.SetIssueMonitoredStatus(_newspaper, monitoringOptions);

            VerifyNotMonitored(e => e.SeasonNumber == 0);
        }

        [Test]
        public void should_not_monitor_season_when_all_issues_are_monitored_except_latest_season()
        {
            _newspaper.Seasons = Builder<Season>.CreateListOfSize(2)
                                             .All()
                                             .With(n => n.Monitored = true)
                                             .Build()
                                             .ToList();

            _issues = Builder<Issue>.CreateListOfSize(5)
                                        .All()
                                        .With(e => e.SeasonNumber = 1)
                                        .With(e => e.IssueFileId = 0)
                                        .With(e => e.AirDateUtc = DateTime.UtcNow.AddDays(-5))
                                        .TheLast(1)
                                        .With(e => e.SeasonNumber = 2)
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(It.IsAny<int>()))
                  .Returns(_issues);

            var monitoringOptions = new MonitoringOptions
            {
                IgnoreIssuesWithoutFiles = true
            };

            Subject.SetIssueMonitoredStatus(_newspaper, monitoringOptions);

            VerifySeasonMonitored(n => n.SeasonNumber == 2);
            VerifySeasonNotMonitored(n => n.SeasonNumber == 1);
        }

        [Test]
        public void should_ignore_issues_when_season_is_not_monitored()
        {
            _newspaper.Seasons.ForEach(s => s.Monitored = false);

            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.UpdateIssues(It.Is<List<Issue>>(l => l.All(e => !e.Monitored))));
        }

        [Test]
        public void should_should_not_monitor_issues_if_season_is_not_monitored()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Seasons = Builder<Season>.CreateListOfSize(2)
                                                                           .TheFirst(1)
                                                                           .With(n => n.Monitored = true)
                                                                           .TheLast(1)
                                                                           .With(n => n.Monitored = false)
                                                                           .Build()
                                                                           .ToList())
                                     .Build();

            var issues = Builder<Issue>.CreateListOfSize(10)
                                           .All()
                                           .With(e => e.Monitored = true)
                                           .With(e => e.IssueFileId = 0)
                                           .With(e => e.AirDateUtc = DateTime.UtcNow.AddDays(-7))
                                           .TheFirst(5)
                                           .With(e => e.SeasonNumber = 1)
                                           .TheLast(5)
                                           .With(e => e.SeasonNumber = 2)
                                           .BuildList();

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(It.IsAny<int>()))
                  .Returns(issues);

            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions
                                                       {
                                                           IgnoreIssuesWithFiles = true,
                                                           IgnoreIssuesWithoutFiles = false
                                                       });

            VerifyMonitored(e => e.SeasonNumber == 1);
            VerifyNotMonitored(e => e.SeasonNumber == 2);
            VerifySeasonMonitored(s => s.SeasonNumber == 1);
            VerifySeasonNotMonitored(s => s.SeasonNumber == 2);
        }

        private void VerifyMonitored(Func<Issue, bool> predicate)
        {
            Mocker.GetMock<IIssueService>()
                .Verify(v => v.UpdateIssues(It.Is<List<Issue>>(l => l.Where(predicate).All(e => e.Monitored))));
        }

        private void VerifyNotMonitored(Func<Issue, bool> predicate)
        {
            Mocker.GetMock<IIssueService>()
                .Verify(v => v.UpdateIssues(It.Is<List<Issue>>(l => l.Where(predicate).All(e => !e.Monitored))));
        }

        private void VerifySeasonMonitored(Func<Season, bool> predicate)
        {
            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Seasons.Where(predicate).All(n => n.Monitored)), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        private void VerifySeasonNotMonitored(Func<Season, bool> predicate)
        {
            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Seasons.Where(predicate).All(n => !n.Monitored)), It.IsAny<bool>(), It.IsAny<bool>()));
        }
    }
}
