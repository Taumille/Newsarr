using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class RenameIssueFileServiceFixture : CoreTest<RenameIssueFileService>
    {
        private Newspaper _newspaper;
        private List<IssueFile> _issueFiles;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .Build();

            _issueFiles = Builder<IssueFile>.CreateListOfSize(2)
                                                .All()
                                                .With(e => e.NewspaperId = _newspaper.Id)
                                                .With(e => e.SeasonNumber = 1)
                                                .Build()
                                                .ToList();

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(_newspaper.Id))
                  .Returns(_newspaper);
        }

        private void GivenNoIssueFiles()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<IssueFile>());
        }

        private void GivenIssueFiles()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(_issueFiles);
        }

        private void GivenMovedFiles()
        {
            Mocker.GetMock<IMoveIssueFiles>()
                  .Setup(s => s.MoveIssueFile(It.IsAny<IssueFile>(), _newspaper));
        }

        [Test]
        public void should_not_publish_event_if_no_files_to_rename()
        {
            GivenNoIssueFiles();

            Subject.Execute(new RenameFilesCommand(_newspaper.Id, new List<int> { 1 }));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<NewspaperRenamedEvent>()), Times.Never());
        }

        [Test]
        public void should_not_publish_event_if_no_files_are_renamed()
        {
            GivenIssueFiles();

            Mocker.GetMock<IMoveIssueFiles>()
                  .Setup(s => s.MoveIssueFile(It.IsAny<IssueFile>(), It.IsAny<Newspaper>()))
                  .Throws(new SameFilenameException("Same file name", "Filename"));

            Subject.Execute(new RenameFilesCommand(_newspaper.Id, new List<int> { 1 }));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<NewspaperRenamedEvent>()), Times.Never());
        }

        [Test]
        public void should_publish_event_if_files_are_renamed()
        {
            GivenIssueFiles();
            GivenMovedFiles();

            Subject.Execute(new RenameFilesCommand(_newspaper.Id, new List<int> { 1 }));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<NewspaperRenamedEvent>()), Times.Once());
        }

        [Test]
        public void should_update_moved_files()
        {
            GivenIssueFiles();
            GivenMovedFiles();

            Subject.Execute(new RenameFilesCommand(_newspaper.Id, new List<int> { 1 }));

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Update(It.IsAny<IssueFile>()), Times.Exactly(2));
        }

        [Test]
        public void should_get_issuefiles_by_ids_only()
        {
            GivenIssueFiles();
            GivenMovedFiles();

            var files = new List<int> { 1 };

            Subject.Execute(new RenameFilesCommand(_newspaper.Id, files));

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Get(files), Times.Once());
        }
    }
}
