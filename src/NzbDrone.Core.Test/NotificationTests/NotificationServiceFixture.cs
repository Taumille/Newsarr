using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests
{
    [TestFixture]
    public class NotificationServiceFixture : CoreTest<NotificationService>
    {
        private Newspaper _newspaper;
        private Mock<INotification> _notification;

        [SetUp]
        public void Setup()
        {
            _newspaper = new Newspaper { Id = 1, Title = "Newspaper Title", Path = @"C:\TV\Newspaper Title".AsOsAgnostic() };

            _notification = new Mock<INotification>();
            _notification.SetupGet(n => n.Definition).Returns(new NotificationDefinition { Id = 1, Name = "Test", OnImportComplete = true });

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.OnGrabEnabled(It.IsAny<bool>()))
                  .Returns([_notification.Object]);

            Mocker.GetMock<INotificationFactory>()
                  .Setup(s => s.OnImportCompleteEnabled(It.IsAny<bool>()))
                  .Returns([_notification.Object]);
        }

        private RemoteIssue GivenRemoteIssue(string title, params int[] seasonNumbers)
        {
            return new RemoteIssue
            {
                Newspaper = _newspaper,
                ParsedIssueInfo = Parser.Parser.ParseTitle(title),
                Issues = seasonNumbers
                    .SelectMany(s => Enumerable.Range(1, 2).Select(e => new Issue { IssueNumber = e, Title = $"Issue {e}" }))
                    .ToList()
            };
        }

        private string GivenImportCompleteMessage(RemoteIssue remoteIssue)
        {
            ImportCompleteMessage sent = null;
            _notification.Setup(n => n.OnImportComplete(It.IsAny<ImportCompleteMessage>())).Callback<ImportCompleteMessage>(m => sent = m);

            var trackedDownload = new TrackedDownload
            {
                RemoteIssue = remoteIssue,
                DownloadItem = new DownloadClientItem
                {
                    DownloadClientInfo = new DownloadClientItemClientInfo(),
                    OutputPath = new OsPath(@"C:\Downloads\Newspaper.Title".AsOsAgnostic())
                }
            };

            Subject.Handle(new DownloadCompletedEvent(trackedDownload, _newspaper, remoteIssue.Issues, [new IssueFile { RelativePath = "Season 1/file.mkv" }], null));

            return sent.Message;
        }
    }
}
