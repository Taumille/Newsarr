using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class NotificationServiceFixture : CoreTest<NotificationService>
    {
        private Series _series;
        private TrackedDownload _trackedDownload;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.SeriesType = SeriesTypes.Daily)
                                     .Build();

            var remoteEpisode = new RemoteEpisode
            {
                Series = _series,
                Episodes = new List<Episode>(),
                ParsedEpisodeInfo = new ParsedEpisodeInfo { Quality = new QualityModel(Quality.SDTV) }
            };

            _trackedDownload = new TrackedDownload
            {
                DownloadItem = new DownloadClientItem { Title = "La Tribune - 17 novembre 2026" },
                RemoteEpisode = remoteEpisode
            };

            Mocker.GetMock<INotificationFactory>()
                  .Setup(f => f.OnManualInteractionEnabled(It.IsAny<bool>()))
                  .Returns(new List<INotification>());
        }

        [Test]
        public void should_not_fail_when_manual_interaction_release_has_no_episodes()
        {
            var message = new ManualInteractionRequiredEvent(_trackedDownload, null);

            Subject.Invoking(s => s.Handle(message)).Should().NotThrow();
        }

        [Test]
        public void should_use_release_title_when_manual_interaction_release_has_no_episodes()
        {
            var notification = new Mock<INotification>();
            notification.SetupGet(n => n.Definition).Returns(new NotificationDefinition());

            Mocker.GetMock<INotificationFactory>()
                  .Setup(f => f.OnManualInteractionEnabled(It.IsAny<bool>()))
                  .Returns(new List<INotification> { notification.Object });

            Subject.Handle(new ManualInteractionRequiredEvent(_trackedDownload, null));

            notification.Verify(n => n.OnManualInteractionRequired(
                It.Is<ManualInteractionRequiredMessage>(m => m.Message == "La Tribune - 17 novembre 2026")), Times.Once());
        }
    }
}
