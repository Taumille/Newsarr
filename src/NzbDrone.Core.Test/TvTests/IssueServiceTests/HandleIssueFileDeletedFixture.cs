using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueServiceTests
{
    [TestFixture]
    public class HandleIssueFileDeletedFixture : CoreTest<IssueService>
    {
        private Newspaper _newspaper;
        private IssueFile _issueFile;
        private List<Issue> _issues;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>
                .CreateNew()
                .Build();

            _issueFile = Builder<IssueFile>
                .CreateNew()
                .With(e => e.NewspaperId = _newspaper.Id)
                .Build();
        }

        private void GivenSingleIssueFile()
        {
            _issues = Builder<Issue>
                .CreateListOfSize(1)
                .All()
                .With(e => e.NewspaperId = _newspaper.Id)
                .With(e => e.Monitored = true)
                .Build()
                .ToList();

            Mocker.GetMock<IIssueRepository>()
                  .Setup(s => s.GetIssueByFileId(_issueFile.Id))
                  .Returns(_issues);
        }

        private void GivenMultiIssueFile()
        {
            _issues = Builder<Issue>
                .CreateListOfSize(2)
                .All()
                .With(e => e.NewspaperId = _newspaper.Id)
                .With(e => e.Monitored = true)
                .Build()
                .ToList();

            Mocker.GetMock<IIssueRepository>()
                  .Setup(s => s.GetIssueByFileId(_issueFile.Id))
                  .Returns(_issues);
        }

        [Test]
        public void should_set_IssueFileId_to_zero()
        {
            GivenSingleIssueFile();

            Subject.Handle(new IssueFileDeletedEvent(_issueFile, DeleteMediaFileReason.MissingFromDisk));

            Mocker.GetMock<IIssueRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Issue>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_update_each_issue_for_file()
        {
            GivenMultiIssueFile();

            Subject.Handle(new IssueFileDeletedEvent(_issueFile, DeleteMediaFileReason.MissingFromDisk));

            Mocker.GetMock<IIssueRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Issue>(), It.IsAny<bool>()), Times.Exactly(2));
        }

        [Test]
        public void should_set_monitored_to_false_if_autoUnmonitor_is_true_and_is_not_for_an_upgrade()
        {
            GivenSingleIssueFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedIssues)
                  .Returns(true);

            Subject.Handle(new IssueFileDeletedEvent(_issueFile, DeleteMediaFileReason.MissingFromDisk));
            Subject.HandleAsync(new NewspaperScannedEvent(_newspaper, new List<string>()));

            Mocker.GetMock<IIssueRepository>()
                .Verify(v => v.SetMonitored(It.IsAny<IEnumerable<int>>(), false), Times.Once());
        }

        [Test]
        public void should_leave_monitored_if_autoUnmonitor_is_true_and_missing_issue_is_replaced()
        {
            GivenSingleIssueFile();

            var newIssueFile = _issueFile.JsonClone();
            newIssueFile.Id = 123;
            newIssueFile.Issues = new LazyLoaded<List<Issue>>(_issues);

            Mocker.GetMock<IConfigService>()
                .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedIssues)
                .Returns(true);

            Subject.Handle(new IssueFileDeletedEvent(_issueFile, DeleteMediaFileReason.MissingFromDisk));
            Subject.Handle(new IssueFileAddedEvent(newIssueFile));
            Subject.HandleAsync(new NewspaperScannedEvent(_newspaper, new List<string>()));

            Mocker.GetMock<IIssueRepository>()
                .Verify(v => v.SetMonitored(It.IsAny<IEnumerable<int>>(), false), Times.Never());
        }

        [Test]
        public void should_leave_monitored_to_true_if_autoUnmonitor_is_false()
        {
            GivenSingleIssueFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedIssues)
                  .Returns(false);

            Subject.Handle(new IssueFileDeletedEvent(_issueFile, DeleteMediaFileReason.Upgrade));

            Mocker.GetMock<IIssueRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Issue>(), false), Times.Once());
        }

        [Test]
        public void should_leave_monitored_to_true_if_autoUnmonitor_is_true_and_is_for_an_upgrade()
        {
            GivenSingleIssueFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedIssues)
                  .Returns(true);

            Subject.Handle(new IssueFileDeletedEvent(_issueFile, DeleteMediaFileReason.Upgrade));

            Mocker.GetMock<IIssueRepository>()
                .Verify(v => v.ClearFileId(It.IsAny<Issue>(), false), Times.Once());
        }

        [Test]
        public void should_leave_monitored_to_true_if_autoUnmonitor_is_true_and_is_for_manual_override()
        {
            GivenSingleIssueFile();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoUnmonitorPreviouslyDownloadedIssues)
                  .Returns(true);

            Subject.Handle(new IssueFileDeletedEvent(_issueFile, DeleteMediaFileReason.ManualOverride));

            Mocker.GetMock<IIssueRepository>()
                  .Verify(v => v.ClearFileId(It.IsAny<Issue>(), false), Times.Once());
        }
    }
}
