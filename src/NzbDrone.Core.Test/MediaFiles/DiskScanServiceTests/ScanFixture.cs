using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.DiskScanServiceTests
{
    [TestFixture]
    public class ScanFixture : CoreTest<DiskScanService>
    {
        private Newspaper _newspaper;
        private string _rootFolder;
        private string _otherNewspaperFolder;

        [SetUp]
        public void Setup()
        {
            _rootFolder = @"C:\Test\TV".AsOsAgnostic();
            _otherNewspaperFolder = @"C:\Test\TV\OtherNewspaper".AsOsAgnostic();
            var newspaperFolder = @"C:\Test\TV\Newspaper".AsOsAgnostic();

            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Path = newspaperFolder)
                                     .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(false);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetParentFolder(It.IsAny<string>()))
                  .Returns((string path) => Directory.GetParent(path).FullName);

            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.GetBestRootFolderPath(It.IsAny<string>()))
                  .Returns(_rootFolder);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByNewspaper(It.IsAny<int>()))
                  .Returns(new List<IssueFile>());
        }

        private void GivenRootFolder(params string[] subfolders)
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_rootFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(_rootFolder))
                  .Returns(subfolders);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderEmpty(_rootFolder))
                  .Returns(subfolders.Empty());

            foreach (var folder in subfolders)
            {
                Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(folder))
                  .Returns(true);
            }
        }

        private void GivenNewspaperFolder()
        {
            GivenRootFolder(_newspaper.Path);
        }

        private void GivenFiles(IEnumerable<string> files)
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(It.IsAny<string>(), true))
                  .Returns(files.ToArray());
        }

        [Test]
        public void should_not_scan_if_root_folder_does_not_exist()
        {
            Subject.Scan(_newspaper);

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.GetFiles(_newspaper.Path, true), Times.Never());

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.CreateFolder(_newspaper.Path), Times.Never());

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<Newspaper>(), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_not_scan_if_newspaper_root_folder_is_empty()
        {
            GivenRootFolder();

            Subject.Scan(_newspaper);

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.GetFiles(_newspaper.Path, true), Times.Never());

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.CreateFolder(_newspaper.Path), Times.Never());

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<Newspaper>(), It.IsAny<List<string>>()), Times.Never());

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.IsAny<List<string>>(), _newspaper, false), Times.Never());
        }

        [Test]
        public void should_create_if_newspaper_folder_does_not_exist_but_create_folder_enabled()
        {
            GivenRootFolder(_otherNewspaperFolder);

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.CreateEmptyNewspaperFolders)
                  .Returns(true);

            Subject.Scan(_newspaper);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.CreateFolder(_newspaper.Path), Times.Once());
        }

        [Test]
        public void should_not_create_if_newspaper_folder_does_not_exist_and_create_folder_disabled()
        {
            GivenRootFolder(_otherNewspaperFolder);

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.CreateEmptyNewspaperFolders)
                  .Returns(false);

            Subject.Scan(_newspaper);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.CreateFolder(_newspaper.Path), Times.Never());
        }

        [Test]
        public void should_clean_but_not_import_if_newspaper_folder_does_not_exist()
        {
            GivenRootFolder(_otherNewspaperFolder);

            Subject.Scan(_newspaper);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.FolderExists(_newspaper.Path), Times.Once());

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<Newspaper>(), It.IsAny<List<string>>()), Times.Once());

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.IsAny<List<string>>(), _newspaper, false), Times.Never());
        }

        [Test]
        public void should_not_scan_various_extras_subfolders()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "Behind the Scenes", "file1.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Deleted Scenes", "file2.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Featurettes", "file3.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Interviews", "file4.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Samples", "file5.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Scenes", "file6.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Shorts", "file7.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Trailers", "file8.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Other", "file9.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Newspaper Title S01E01 (1080p BluRay x265 10bit Tigole).mkv").AsOsAgnostic(),
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_not_scan_featurettes_subfolders()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "Featurettes", "An Epic Reborn.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Featurettes", "Deleted & Alternate Scenes.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Featurettes", "En Garde - Multi-Angle Dailies.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Featurettes", "Layer-By-Layer - Sound Design - Multiple Audio.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Newspaper Title S01E01 (1080p BluRay x265 10bit Tigole).mkv").AsOsAgnostic(),
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_clean_but_not_import_if_newspaper_folder_does_not_exist_and_create_folder_enabled()
        {
            GivenRootFolder(_otherNewspaperFolder);

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.CreateEmptyNewspaperFolders)
                  .Returns(true);

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<Newspaper>(), It.IsAny<List<string>>()), Times.Once());

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.IsAny<List<string>>(), _newspaper, false), Times.Never());
        }

        [Test]
        public void should_find_files_at_root_of_newspaper_folder()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "file1.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "s01e01.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 2), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_not_scan_extras_subfolder()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "EXTRAS", "file1.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Extras", "file2.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "EXTRAs", "file3.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "ExTrAs", "file4.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", "s01e01.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.GetFiles(It.IsAny<string>(), It.IsAny<bool>()), Times.Exactly(2));

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_not_scan_AppleDouble_subfolder()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, ".AppleDouble", "file1.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, ".appledouble", "file2.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", "s01e01.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_scan_extras_newspaper_and_subfolders()
        {
            _newspaper.Path = @"C:\Test\TV\Extras".AsOsAgnostic();

            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "Extras", "file1.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, ".AppleDouble", "file2.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", "s01e01.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", "s01e02.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 2", "s02e01.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 2", "s02e02.mkv").AsOsAgnostic(),
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 4), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_not_scan_subfolders_that_start_with_period()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, ".@__thumb", "file1.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, ".@__THUMB", "file2.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, ".hidden", "file2.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", "s01e01.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_scan_files_that_start_with_period()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "Season 1", ".s01e01.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_not_scan_subfolder_of_season_folder_that_starts_with_a_period()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "Season 1", ".@__thumb", "file1.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", ".@__THUMB", "file2.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", ".hidden", "file2.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", ".AppleDouble", "s01e01.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", "s01e01.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_not_scan_Synology_eaDir()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "@eaDir", "file1.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", "s01e01.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_not_scan_thumb_folder()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, ".@__thumb", "file1.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", "s01e01.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_scan_dotHack_folder()
        {
            _newspaper.Path = @"C:\Test\TV\.hack".AsOsAgnostic();

            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "Season 1", "file1.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Season 1", "s01e01.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 2), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_exclude_inline_extra_files()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "Newspaper Title S01E01.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "Deleted Scenes-deleted.mkv").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "The World of Pandora-other.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_exclude_osx_metadata_files()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_newspaper.Path, "._24 The Status Quo Combustion.mp4").AsOsAgnostic(),
                           Path.Combine(_newspaper.Path, "24 The Status Quo Combustion.mkv").AsOsAgnostic()
                       });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());
        }

        [Test]
        public void should_not_scan_excluded_files()
        {
            GivenNewspaperFolder();

            GivenFiles(new List<string>
            {
                Path.Combine(_newspaper.Path, ".DS_Store").AsOsAgnostic(),
                Path.Combine(_newspaper.Path, ".unmanic").AsOsAgnostic(),
                Path.Combine(_newspaper.Path, ".unmanic.part").AsOsAgnostic(),
                Path.Combine(_newspaper.Path, "24 The Status Quo Combustion.mkv").AsOsAgnostic()
            });

            Subject.Scan(_newspaper);

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _newspaper, false), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.Is<NewspaperScannedEvent>(c => c.Newspaper != null && c.PossibleExtraFiles.Count == 0)), Times.Once());
        }
    }
}
