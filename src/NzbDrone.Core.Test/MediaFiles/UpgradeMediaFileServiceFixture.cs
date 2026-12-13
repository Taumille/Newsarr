using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class UpgradeMediaFileServiceFixture : CoreTest<UpgradeMediaFileService>
    {
        private IssueFile _issueFile;
        private LocalIssue _localIssue;

        [SetUp]
        public void Setup()
        {
            _localIssue = new LocalIssue();
            _localIssue.Newspaper = new Newspaper
                                   {
                                       Path = @"C:\Test\TV\Newspaper".AsOsAgnostic()
                                   };

            _issueFile = Builder<IssueFile>
                .CreateNew()
                .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderExists(Directory.GetParent(_localIssue.Newspaper.Path).FullName))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FileExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.GetParentFolder(It.IsAny<string>()))
                  .Returns<string>(c => Path.GetDirectoryName(c));
        }

        private void GivenSingleIssueWithSingleIssueFile()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new IssueFile
                                                                                {
                                                                                    Id = 1,
                                                                                    RelativePath = @"Season 01\30.rock.s01e01.avi",
                                                                                })
                                                     .Build()
                                                     .ToList();
        }

        private void GivenMultipleIssuesWithSingleIssueFile()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new IssueFile
                                                                                {
                                                                                    Id = 1,
                                                                                    RelativePath = @"Season 01\30.rock.s01e01.avi",
                                                                                })
                                                     .Build()
                                                     .ToList();
        }

        private void GivenMultipleIssuesWithMultipleIssueFiles()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(2)
                                                     .TheFirst(1)
                                                     .With(e => e.IssueFile = new IssueFile
                                                                                {
                                                                                    Id = 1,
                                                                                    RelativePath = @"Season 01\30.rock.s01e01.avi",
                                                                                })
                                                     .TheNext(1)
                                                     .With(e => e.IssueFile = new IssueFile
                                                                                {
                                                                                    Id = 2,
                                                                                    RelativePath = @"Season 01\30.rock.s01e02.avi",
                                                                                })
                                                     .Build()
                                                     .ToList();
        }

        [Test]
        public void should_delete_single_issue_file_once()
        {
            GivenSingleIssueWithSingleIssueFile();

            Subject.UpgradeIssueFile(_issueFile, _localIssue);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_the_same_issue_file_only_once()
        {
            GivenMultipleIssuesWithSingleIssueFile();

            Subject.UpgradeIssueFile(_issueFile, _localIssue);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_delete_multiple_different_issue_files()
        {
            GivenMultipleIssuesWithMultipleIssueFiles();

            Subject.UpgradeIssueFile(_issueFile, _localIssue);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(2));
        }

        [Test]
        public void should_delete_issue_file_from_database()
        {
            GivenSingleIssueWithSingleIssueFile();

            Subject.UpgradeIssueFile(_issueFile, _localIssue);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(It.IsAny<IssueFile>(), DeleteMediaFileReason.Upgrade), Times.Once());
        }

        [Test]
        public void should_delete_existing_file_fromdb_if_file_doesnt_exist()
        {
            GivenSingleIssueWithSingleIssueFile();

            Mocker.GetMock<IDiskProvider>()
                .Setup(c => c.FileExists(It.IsAny<string>()))
                .Returns(false);

            Subject.UpgradeIssueFile(_issueFile, _localIssue);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localIssue.Issues.Single().IssueFile, DeleteMediaFileReason.Upgrade), Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_try_to_recyclebin_existing_file_if_file_doesnt_exist()
        {
            GivenSingleIssueWithSingleIssueFile();

            Mocker.GetMock<IDiskProvider>()
                .Setup(c => c.FileExists(It.IsAny<string>()))
                .Returns(false);

            Subject.UpgradeIssueFile(_issueFile, _localIssue);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(It.IsAny<string>(), It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_return_old_issue_file_in_oldFiles()
        {
            GivenSingleIssueWithSingleIssueFile();

            Subject.UpgradeIssueFile(_issueFile, _localIssue).OldFiles.Count.Should().Be(1);
        }

        [Test]
        public void should_return_old_issue_files_in_oldFiles()
        {
            GivenMultipleIssuesWithMultipleIssueFiles();

            Subject.UpgradeIssueFile(_issueFile, _localIssue).OldFiles.Count.Should().Be(2);
        }

        [Test]
        public void should_throw_if_there_are_existing_issue_files_and_the_root_folder_is_missing()
        {
            GivenSingleIssueWithSingleIssueFile();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderExists(Directory.GetParent(_localIssue.Newspaper.Path).FullName))
                  .Returns(false);

            Assert.Throws<RootFolderNotFoundException>(() => Subject.UpgradeIssueFile(_issueFile, _localIssue));

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localIssue.Issues.Single().IssueFile, DeleteMediaFileReason.Upgrade), Times.Never());
        }

        [Test]
        public void should_import_if_existing_file_doesnt_exist_in_db()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(null))
                                                     .Build()
                                                     .ToList();

            Subject.UpgradeIssueFile(_issueFile, _localIssue);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_localIssue.Issues.Single().IssueFile, It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }
    }
}
