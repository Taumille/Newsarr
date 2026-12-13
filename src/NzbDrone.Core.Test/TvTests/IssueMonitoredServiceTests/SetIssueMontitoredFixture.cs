using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueMonitoredServiceTests
{
    [TestFixture]
    public class SetIssueMontitoredFixture : CoreTest<IssueMonitoredService>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Status = NewspaperStatusType.Continuing)
                                     .With(s => s.Seasons = new List<Season>
                                                            {
                                                                new Season { SeasonNumber = 0, Monitored = true },
                                                                new Season { SeasonNumber = 1, Monitored = true },
                                                                new Season { SeasonNumber = 2, Monitored = true }
                                                            })
                                     .Build();

            GivenMonitoredSeasons(_newspaper.Seasons.Where(s => s.SeasonNumber > 0 && s.Monitored)
                                                 .Select(s => s.SeasonNumber)
                                                 .ToArray());
        }

        private void GivenMonitoredSeasons(params int[] seasonNumbers)
        {
            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.SetIssueMonitoredByNewspaper(It.IsAny<int>(), It.IsAny<MonitorTypes>(), It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(seasonNumbers.ToList());
        }

        [Test]
        public void should_update_newspaper_without_changing_issues_when_options_are_null()
        {
            Subject.SetIssueMonitoredStatus(_newspaper, null);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.IsAny<Newspaper>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.SetIssueMonitoredByNewspaper(It.IsAny<int>(), It.IsAny<MonitorTypes>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_do_nothing_when_skip()
        {
            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions { Monitor = MonitorTypes.Skip });

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.SetIssueMonitoredByNewspaper(It.IsAny<int>(), It.IsAny<MonitorTypes>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.IsAny<Newspaper>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_apply_monitored_status_with_first_and_last_season()
        {
            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions { Monitor = MonitorTypes.Missing });

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.SetIssueMonitoredByNewspaper(_newspaper.Id, MonitorTypes.Missing, 1, 2), Times.Once());
        }

        [Test]
        public void should_monitor_last_season_when_monitoring_all()
        {
            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions { Monitor = MonitorTypes.All });

            VerifySeasonMonitored(2);
        }

        [Test]
        public void should_monitor_last_season_when_monitoring_future_and_newspaper_continuing()
        {
            _newspaper.Status = NewspaperStatusType.Continuing;

            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifySeasonMonitored(2);
        }

        [Test]
        public void should_monitor_last_season_when_monitoring_future_and_newspaper_upcoming()
        {
            _newspaper.Status = NewspaperStatusType.Upcoming;

            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifySeasonMonitored(2);
        }

        [Test]
        public void should_not_monitor_last_season_when_monitoring_future_and_newspaper_ended()
        {
            _newspaper.Status = NewspaperStatusType.Ended;

            GivenMonitoredSeasons();

            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions { Monitor = MonitorTypes.Future });

            VerifySeasonNotMonitored(2);
        }

        [Test]
        public void should_not_monitor_first_season_when_monitoring_pilot()
        {
            GivenMonitoredSeasons(1);

            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions { Monitor = MonitorTypes.Pilot });

            VerifySeasonNotMonitored(1);
        }

        [Test]
        public void should_monitor_season_with_monitored_issues()
        {
            GivenMonitoredSeasons(1);

            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions { Monitor = MonitorTypes.Missing });

            VerifySeasonMonitored(1);
            VerifySeasonNotMonitored(2);
        }

        [Test]
        public void should_unmonitor_seasons_without_monitored_issues()
        {
            GivenMonitoredSeasons();

            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions { Monitor = MonitorTypes.None });

            VerifySeasonNotMonitored(0);
            VerifySeasonNotMonitored(1);
            VerifySeasonNotMonitored(2);
        }

        [Test]
        public void should_monitor_specials_season_when_specials_have_monitored_issues()
        {
            GivenMonitoredSeasons(0);

            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions { Monitor = MonitorTypes.MonitorSpecials });

            VerifySeasonMonitored(0);
        }

        private void VerifySeasonMonitored(int seasonNumber)
        {
            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Seasons.Single(n => n.SeasonNumber == seasonNumber).Monitored), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        private void VerifySeasonNotMonitored(int seasonNumber)
        {
            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => !s.Seasons.Single(n => n.SeasonNumber == seasonNumber).Monitored), It.IsAny<bool>(), It.IsAny<bool>()));
        }
    }
}
