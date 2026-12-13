using System.IO;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.MediaFileDeletionService
{
    [TestFixture]
    public class DeleteIssueFileFixture : CoreTest<Core.MediaFiles.MediaFileDeletionService>
    {
        private const string ROOT_FOLDER = @"C:\Test\TV";
        private Newspaper _newspaper;
        private IssueFile _issueFile;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Path = Path.Combine(ROOT_FOLDER, "Newspaper Title"))
                                     .Build();

            _issueFile = Builder<IssueFile>.CreateNew()
                                               .With(f => f.RelativePath = "Newspaper Title - S01E01")
                                               .With(f => f.Path = Path.Combine(_newspaper.Path, "Newspaper Title - S01E01"))
                                               .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetParentFolder(_newspaper.Path))
                  .Returns(ROOT_FOLDER);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetParentFolder(_issueFile.Path))
                  .Returns(_newspaper.Path);
        }

        private void GivenRootFolderExists()
        {
            Mocker.GetMock<IRootFolderService>()
                .Setup(s => s.GetBestRootFolderPath(_newspaper.Path))
                .Returns(ROOT_FOLDER);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(ROOT_FOLDER))
                  .Returns(true);
        }

        private void GivenRootFolderHasFolders()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(ROOT_FOLDER))
                  .Returns(new[] { _newspaper.Path });
        }

        private void GivenNewspaperFolderExists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_newspaper.Path))
                  .Returns(true);
        }

        [Test]
        public void should_throw_if_root_folder_does_not_exist()
        {
            Assert.Throws<NzbDroneClientException>(() => Subject.DeleteIssueFile(_newspaper, _issueFile));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_should_throw_if_root_folder_is_empty()
        {
            GivenRootFolderExists();

            Assert.Throws<NzbDroneClientException>(() => Subject.DeleteIssueFile(_newspaper, _issueFile));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_delete_from_db_if_newspaper_folder_does_not_exist()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();

            Subject.DeleteIssueFile(_newspaper, _issueFile);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_issueFile, DeleteMediaFileReason.Manual), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(_issueFile.Path, It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_delete_from_db_if_issue_file_does_not_exist()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();
            GivenNewspaperFolderExists();

            Subject.DeleteIssueFile(_newspaper, _issueFile);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_issueFile, DeleteMediaFileReason.Manual), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(_issueFile.Path, It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_delete_from_disk_and_db_if_issue_file_exists()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();
            GivenNewspaperFolderExists();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_issueFile.Path))
                  .Returns(true);

            Subject.DeleteIssueFile(_newspaper, _issueFile);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(_issueFile.Path, "Newspaper Title"), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_issueFile, DeleteMediaFileReason.Manual), Times.Once());
        }

        [Test]
        public void should_handle_error_deleting_issue_file()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();
            GivenNewspaperFolderExists();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_issueFile.Path))
                  .Returns(true);

            Mocker.GetMock<IRecycleBinProvider>()
                  .Setup(s => s.DeleteFile(_issueFile.Path, "Newspaper Title"))
                  .Throws(new IOException());

            Assert.Throws<NzbDroneClientException>(() => Subject.DeleteIssueFile(_newspaper, _issueFile));

            ExceptionVerification.ExpectedErrors(1);
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(_issueFile.Path, "Newspaper Title"), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_issueFile, DeleteMediaFileReason.Manual), Times.Never());
        }
    }
}
