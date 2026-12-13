using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class MediaFileTableCleanupServiceFixture : CoreTest<MediaFileTableCleanupService>
    {
        private const string DELETED_PATH = "ANY FILE WITH THIS PATH IS CONSIDERED DELETED!";
        private List<Issue> _issues;
        private Newspaper _newspaper;

        [SetUp]
        public void SetUp()
        {
            _issues = Builder<Issue>.CreateListOfSize(10)
                  .Build()
                  .ToList();

            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\TV\Newspaper".AsOsAgnostic())
                                     .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(e => e.FileExists(It.Is<string>(c => !c.Contains(DELETED_PATH))))
                  .Returns(true);

            Mocker.GetMock<IIssueService>()
                  .Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                  .Returns(_issues);
        }

        private void GivenIssueFiles(IEnumerable<IssueFile> issueFiles)
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(c => c.GetFilesByNewspaper(It.IsAny<int>()))
                  .Returns(issueFiles.ToList());
        }

        private void GivenFilesAreNotAttachedToIssue()
        {
            _issues.ForEach(e => e.IssueFileId = 0);

            Mocker.GetMock<IIssueService>()
                  .Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                  .Returns(_issues);
        }

        private List<string> FilesOnDisk(IEnumerable<IssueFile> issueFiles)
        {
            return issueFiles.Select(e => Path.Combine(_newspaper.Path, e.RelativePath)).ToList();
        }

        [Test]
        public void should_skip_files_that_exist_in_disk()
        {
            var issueFiles = Builder<IssueFile>.CreateListOfSize(10)
                .Build();

            GivenIssueFiles(issueFiles);

            Subject.Clean(_newspaper, FilesOnDisk(issueFiles));

            Mocker.GetMock<IIssueService>().Verify(c => c.UpdateIssue(It.IsAny<Issue>()), Times.Never());
        }

        [Test]
        public void should_delete_non_existent_files()
        {
            var issueFiles = Builder<IssueFile>.CreateListOfSize(10)
                .Random(2)
                .With(c => c.RelativePath = DELETED_PATH)
                .Build();

            GivenIssueFiles(issueFiles);

            Subject.Clean(_newspaper, FilesOnDisk(issueFiles.Where(e => e.RelativePath != DELETED_PATH)));

            Mocker.GetMock<IMediaFileService>().Verify(c => c.Delete(It.Is<IssueFile>(e => e.RelativePath == DELETED_PATH), DeleteMediaFileReason.MissingFromDisk), Times.Exactly(2));
        }

        [Test]
        public void should_delete_files_that_dont_belong_to_any_issues()
        {
            var issueFiles = Builder<IssueFile>.CreateListOfSize(10)
                                .Random(10)
                                .With(c => c.RelativePath = "ExistingPath")
                                .Build();

            GivenIssueFiles(issueFiles);
            GivenFilesAreNotAttachedToIssue();

            Subject.Clean(_newspaper, FilesOnDisk(issueFiles));

            Mocker.GetMock<IMediaFileService>().Verify(c => c.Delete(It.IsAny<IssueFile>(), DeleteMediaFileReason.NoLinkedIssues), Times.Exactly(10));
        }

        [Test]
        public void should_unlink_issue_when_issueFile_does_not_exist()
        {
            GivenIssueFiles(new List<IssueFile>());

            Subject.Clean(_newspaper, new List<string>());

            Mocker.GetMock<IIssueService>().Verify(c => c.UpdateIssue(It.Is<Issue>(e => e.IssueFileId == 0)), Times.Exactly(10));
        }

        [Test]
        public void should_not_update_issue_when_issueFile_exists()
        {
            var issueFiles = Builder<IssueFile>.CreateListOfSize(10)
                                .Random(10)
                                .With(c => c.RelativePath = "ExistingPath")
                                .Build();

            GivenIssueFiles(issueFiles);

            Subject.Clean(_newspaper, FilesOnDisk(issueFiles));

            Mocker.GetMock<IIssueService>().Verify(c => c.UpdateIssue(It.IsAny<Issue>()), Times.Never());
        }
    }
}
