using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using Newsarr.Api.V5.Newspaper;
using NUnit.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Api.Test.v5.NewspaperMonitor
{
    [TestFixture]
    public class NewspaperMonitorControllerFixture : TestBase<NewspaperMonitorController>
    {
        private Newspaper _first;
        private Newspaper _second;

        [SetUp]
        public void Setup()
        {
            _first = new Newspaper { Id = 1 };
            _second = new Newspaper { Id = 2 };
        }

        [Test]
        public void should_set_issue_monitored_status_for_each_newspaper()
        {
            var resource = new NewspaperMonitorResource
            {
                Newspaper = new List<NewspaperMonitorNewspaperResource>
                {
                    new() { Id = 1 },
                    new() { Id = 2 }
                },
                MonitoringOptions = new MonitoringOptionsResource { Monitor = MonitorTypes.All }
            };

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Newspaper> { _first, _second });

            var result = Subject.UpdateAll(resource);

            result.Should().BeOfType<NoContent>();

            Mocker.GetMock<IIssueMonitoredService>()
                  .Verify(s => s.SetIssueMonitoredStatus(_first, It.IsAny<MonitoringOptions>()), Times.Once);

            Mocker.GetMock<IIssueMonitoredService>()
                  .Verify(s => s.SetIssueMonitoredStatus(_second, It.IsAny<MonitoringOptions>()), Times.Once);
        }

        [Test]
        public void should_set_monitored_flag_from_resource()
        {
            var resource = new NewspaperMonitorResource
            {
                Newspaper = new List<NewspaperMonitorNewspaperResource>
                {
                    new() { Id = 1, Monitored = false }
                },
                MonitoringOptions = new MonitoringOptionsResource { Monitor = MonitorTypes.All }
            };

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Newspaper> { _first });

            Subject.UpdateAll(resource);

            _first.Monitored.Should().BeFalse();
        }

        [Test]
        public void should_unmonitor_newspaper_when_monitor_is_none()
        {
            var resource = new NewspaperMonitorResource
            {
                Newspaper = new List<NewspaperMonitorNewspaperResource>
                {
                    new() { Id = 1, Monitored = true }
                },
                MonitoringOptions = new MonitoringOptionsResource { Monitor = MonitorTypes.None }
            };

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Newspaper> { _first });

            Subject.UpdateAll(resource);

            Mocker.GetMock<IIssueMonitoredService>()
                  .Verify(
                      s => s.SetIssueMonitoredStatus(
                          It.Is<Newspaper>(n => n.Id == 1 && !n.Monitored),
                          It.IsAny<MonitoringOptions>()),
                      Times.Once);
        }
    }
}
