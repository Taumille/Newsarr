using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Extras;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras
{
    [TestFixture]
    public class ExtraServiceFixture : CoreTest<ExtraService>
    {
        private Newspaper _newspaper;
        private IssueFile _issueFile;
        private LocalIssue _localIssue;

        private string _newspaperFolder;
        private string _issueFolder;

        private Mock<IManageExtraFiles> _subtitleService;
        private Mock<IManageExtraFiles> _otherExtraService;

        [SetUp]
        public void Setup()
        {
            _newspaperFolder = @"C:\Test\TV\Newspaper Title".AsOsAgnostic();
            _issueFolder = @"C:\Test\Unsorted TV\Newspaper.Title.S01".AsOsAgnostic();

            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Path = _newspaperFolder)
                                     .Build();

            var issues = Builder<Issue>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.SeasonNumber = 1)
                                           .Build()
                                           .ToList();

            _issueFile = Builder<IssueFile>.CreateNew()
                                               .With(f => f.Path = Path.Combine(_newspaper.Path, "Season 1", "Newspaper Title - S01E01.mkv").AsOsAgnostic())
                                               .With(f => f.RelativePath = @"Season 1\Newspaper Title - S01E01.mkv".AsOsAgnostic())
                                               .Build();

            _localIssue = Builder<LocalIssue>.CreateNew()
                                                 .With(l => l.Newspaper = _newspaper)
                                                 .With(l => l.Issues = issues)
                                                 .With(l => l.Path = Path.Combine(_issueFolder, "Newspaper.Title.S01E01.mkv").AsOsAgnostic())
                                                 .Build();

            _subtitleService = new Mock<IManageExtraFiles>();
            _subtitleService.SetupGet(s => s.Order).Returns(0);
            _subtitleService.Setup(s => s.CanImportFile(It.IsAny<LocalIssue>(), It.IsAny<IssueFile>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()))
                .Returns(false);
            _subtitleService.Setup(s => s.CanImportFile(It.IsAny<LocalIssue>(), It.IsAny<IssueFile>(), It.IsAny<string>(), ".srt", It.IsAny<bool>()))
                .Returns(true);

            _otherExtraService = new Mock<IManageExtraFiles>();
            _otherExtraService.SetupGet(s => s.Order).Returns(1);
            _otherExtraService.Setup(s => s.CanImportFile(It.IsAny<LocalIssue>(), It.IsAny<IssueFile>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()))
                .Returns(true);

            Mocker.SetConstant<IEnumerable<IManageExtraFiles>>(new[]
            {
                _subtitleService.Object,
                _otherExtraService.Object
            });

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(false);

            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetParentFolder(It.IsAny<string>()))
                  .Returns((string path) => Directory.GetParent(path).FullName);

            WithExistingFolder(_newspaper.Path);
            WithExistingFile(_issueFile.Path);
            WithExistingFile(_localIssue.Path);

            Mocker.GetMock<IConfigService>().Setup(v => v.ImportExtraFiles).Returns(true);
            Mocker.GetMock<IConfigService>().Setup(v => v.ExtraFileExtensions).Returns("nfo,srt");
        }

        private void WithExistingFolder(string path, bool exists = true)
        {
            var dir = Path.GetDirectoryName(path);

            if (exists && dir.IsNotNullOrWhiteSpace())
            {
                WithExistingFolder(dir);
            }

            Mocker.GetMock<IDiskProvider>().Setup(v => v.FolderExists(path)).Returns(exists);
        }

        private void WithExistingFile(string path, bool exists = true, int size = 1000)
        {
            var dir = Path.GetDirectoryName(path);

            if (exists && dir.IsNotNullOrWhiteSpace())
            {
                WithExistingFolder(dir);
            }

            Mocker.GetMock<IDiskProvider>().Setup(v => v.FileExists(path)).Returns(exists);
            Mocker.GetMock<IDiskProvider>().Setup(v => v.GetFileSize(path)).Returns(size);
        }

        private void WithExistingFiles(List<string> files)
        {
            foreach (var file in files)
            {
                WithExistingFile(file);
            }

            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(_issueFolder, It.IsAny<bool>()))
                  .Returns(files.ToArray());
        }

        [Test]
        public void should_not_pass_file_if_import_disabled()
        {
            Mocker.GetMock<IConfigService>().Setup(v => v.ImportExtraFiles).Returns(false);

            var nfofile = Path.Combine(_issueFolder, "Newspaper.Title.S01E01.nfo").AsOsAgnostic();

            var files = new List<string>
            {
                _localIssue.Path,
                nfofile
            };

            WithExistingFiles(files);

            Subject.ImportIssue(_localIssue, _issueFile, true);

            _subtitleService.Verify(v => v.CanImportFile(_localIssue, _issueFile, It.IsAny<string>(), It.IsAny<string>(), true), Times.Never());
            _otherExtraService.Verify(v => v.CanImportFile(_localIssue, _issueFile, It.IsAny<string>(), It.IsAny<string>(), true), Times.Never());
        }

        [Test]
        [TestCase("Newspaper Title - S01E01.sub")]
        [TestCase("Newspaper Title - S01E01.ass")]
        public void should_not_pass_unwanted_file(string filePath)
        {
            Mocker.GetMock<IConfigService>().Setup(v => v.ImportExtraFiles).Returns(false);

            var nfofile = Path.Combine(_issueFolder, filePath).AsOsAgnostic();

            var files = new List<string>
            {
                _localIssue.Path,
                nfofile
            };

            WithExistingFiles(files);

            Subject.ImportIssue(_localIssue, _issueFile, true);

            _subtitleService.Verify(v => v.CanImportFile(_localIssue, _issueFile, It.IsAny<string>(), It.IsAny<string>(), true), Times.Never());
            _otherExtraService.Verify(v => v.CanImportFile(_localIssue, _issueFile, It.IsAny<string>(), It.IsAny<string>(), true), Times.Never());
        }

        [Test]
        public void should_pass_subtitle_file_to_subtitle_service()
        {
            var subtitleFile = Path.Combine(_issueFolder, "Newspaper.Title.S01E01.en.srt").AsOsAgnostic();

            var files = new List<string>
            {
                _localIssue.Path,
                subtitleFile
            };

            WithExistingFiles(files);

            Subject.ImportIssue(_localIssue, _issueFile, true);

            _subtitleService.Verify(v => v.ImportFiles(_localIssue, _issueFile, new List<string> { subtitleFile }, true), Times.Once());
            _otherExtraService.Verify(v => v.ImportFiles(_localIssue, _issueFile, new List<string> { subtitleFile }, true), Times.Never());
        }

        [Test]
        public void should_pass_nfo_file_to_other_service()
        {
            var nfofile = Path.Combine(_issueFolder, "Newspaper.Title.S01E01.nfo").AsOsAgnostic();

            var files = new List<string>
            {
                _localIssue.Path,
                nfofile
            };

            WithExistingFiles(files);

            Subject.ImportIssue(_localIssue, _issueFile, true);

            _subtitleService.Verify(v => v.ImportFiles(_localIssue, _issueFile, new List<string> { nfofile }, true), Times.Never());
            _otherExtraService.Verify(v => v.ImportFiles(_localIssue, _issueFile, new List<string> { nfofile }, true), Times.Once());
        }

        [Test]
        public void should_search_subtitles_when_importing_from_job_folder()
        {
            _localIssue.FolderIssueInfo = new ParsedIssueInfo();

            var subtitleFile = Path.Combine(_issueFolder, "Newspaper.Title.S01E01.en.srt").AsOsAgnostic();

            var files = new List<string>
            {
                _localIssue.Path,
                subtitleFile
            };

            WithExistingFiles(files);

            Subject.ImportIssue(_localIssue, _issueFile, true);

            Mocker.GetMock<IDiskProvider>().Verify(v => v.GetFiles(_issueFolder, true), Times.Once);
            Mocker.GetMock<IDiskProvider>().Verify(v => v.GetFiles(_issueFolder, false), Times.Never);
        }

        [Test]
        public void should_not_search_subtitles_when_not_importing_from_job_folder()
        {
            _localIssue.FolderIssueInfo = null;

            var subtitleFile = Path.Combine(_issueFolder, "Newspaper.Title.S01E01.en.srt").AsOsAgnostic();

            var files = new List<string>
            {
                _localIssue.Path,
                subtitleFile
            };

            WithExistingFiles(files);

            Subject.ImportIssue(_localIssue, _issueFile, true);

            Mocker.GetMock<IDiskProvider>().Verify(v => v.GetFiles(_issueFolder, true), Times.Never);
            Mocker.GetMock<IDiskProvider>().Verify(v => v.GetFiles(_issueFolder, false), Times.Once);
        }
    }
}
