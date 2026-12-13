using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.MediaFiles.IssueImport.Aggregation;
using NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.IssueImport.Specifications;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport
{
    [TestFixture]
    public class MultiSeasonImportFixture : CoreTest<CompletedDownloadService>
    {
        private const string Title = "Friends.S01-S03.1080p.BluRay.x264-GRP";

        private Newspaper _newspaper;
        private List<Issue> _issues;
        private string _root;
        private List<string> _files;
        private TrackedDownload _trackedDownload;

        [SetUp]
        public void Setup()
        {
            _newspaper = new Newspaper
            {
                Id = 1,
                Title = "Friends",
                CleanTitle = "friends",
                NewspaperType = NewspaperTypes.Standard,
                SeasonType = SeasonType.Official,
                QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() },
                Path = @"C:\TV\Friends".AsOsAgnostic()
            };

            _issues = Enumerable.Range(1, 3)
                .SelectMany(s => Enumerable.Range(1, 2).Select(e => new Issue { Id = (s * 10) + e, NewspaperId = 1, SeasonNumber = s, IssueNumber = e }))
                .ToList();

            _root = Path.Combine(@"C:\Downloads".AsOsAgnostic(), Title);

            _files = _issues.Select(e => Path.Combine(_root, $"Season {e.SeasonNumber}", $"Friends.S{e.SeasonNumber:00}E{e.IssueNumber:00}.1080p.BluRay.x264-GRP.mkv")).ToList();

            _trackedDownload = new TrackedDownload
            {
                State = TrackedDownloadState.ImportPending,
                DownloadItem = new DownloadClientItem
                {
                    Title = Title,
                    DownloadId = "abc",
                    Status = DownloadItemStatus.Completed,
                    OutputPath = new OsPath(_root),
                    DownloadClientInfo = new DownloadClientItemClientInfo()
                },
                RemoteIssue = new RemoteIssue
                {
                    Newspaper = _newspaper,
                    Issues = _issues,
                    ParsedIssueInfo = Parser.Parser.ParseTitle(Title)
                }
            };

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssue(1, It.IsAny<int>(), It.IsAny<int>()))
                  .Returns<int, int, int>((_, s, e) => _issues.SingleOrDefault(x => x.SeasonNumber == s && x.IssueNumber == e));

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssuesBySeason(1, It.IsAny<int>()))
                  .Returns<int, int>((_, s) => _issues.Where(x => x.SeasonNumber == s).ToList());

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(1))
                  .Returns(() => _issues);

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindSceneMappings(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(new Dictionary<int, SceneMapping>());

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Newspaper> { _newspaper });

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<IssueHistory>());

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByIssueId(It.IsAny<int>()))
                  .Returns(new List<IssueHistory>());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.FilterExistingFiles(It.IsAny<List<string>>(), It.IsAny<Newspaper>()))
                  .Returns<List<string>, Newspaper>((f, _) => f);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Add(It.IsAny<IssueFile>()))
                  .Returns<IssueFile>(f => f);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Setup(s => s.UpgradeIssueFile(It.IsAny<IssueFile>(), It.IsAny<LocalIssue>(), It.IsAny<bool>()))
                  .Returns(new IssueFileMoveResult());

            Mocker.GetMock<IDetectSample>()
                  .Setup(s => s.IsSample(It.IsAny<Newspaper>(), It.IsAny<string>(), It.IsAny<bool>()))
                  .Returns(DetectSampleResult.NotSample);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_root))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFileSize(It.IsAny<string>()))
                  .Returns(1000000000);

            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.GetVideoFiles(_root, true))
                  .Returns(() => _files.ToArray());

            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());

            Mocker.GetMock<IProvideImportItemService>()
                  .Setup(s => s.ProvideImportItem(It.IsAny<DownloadClientItem>(), It.IsAny<DownloadClientItem>()))
                  .Returns<DownloadClientItem, DownloadClientItem>((i, _) => i);

            Mocker.SetConstant<IParsingService>(Mocker.Resolve<ParsingService>());

            Mocker.SetConstant<IEnumerable<IAggregateLocalIssue>>(new IAggregateLocalIssue[]
            {
                Mocker.Resolve<AggregateReleaseInfo>(),
                Mocker.Resolve<AggregateQuality>(),
                Mocker.Resolve<AggregateIssues>()
            });

            Mocker.SetConstant<IAggregationService>(Mocker.Resolve<AggregationService>());

            Mocker.SetConstant<IEnumerable<IImportDecisionEngineSpecification>>(new IImportDecisionEngineSpecification[]
            {
                Mocker.Resolve<FullSeasonSpecification>(),
                Mocker.Resolve<MultiSeasonPackSpecification>(),
                Mocker.Resolve<MatchesFolderSpecification>(),
                Mocker.Resolve<MatchesGrabSpecification>(),
                Mocker.Resolve<AlreadyImportedSpecification>(),
                Mocker.Resolve<UpgradeSpecification>()
            });

            Mocker.SetConstant<IMakeImportDecision>(Mocker.Resolve<ImportDecisionMaker>());
            Mocker.SetConstant<IImportApprovedIssues>(Mocker.Resolve<ImportApprovedIssues>());
            Mocker.SetConstant<IDownloadedIssuesImportService>(Mocker.Resolve<DownloadedIssuesImportService>());
        }

        [Test]
        public void should_import_every_season_of_a_completed_multi_season_download()
        {
            Subject.Import(_trackedDownload);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeIssueFile(It.IsAny<IssueFile>(), It.IsAny<LocalIssue>(), It.IsAny<bool>()), Times.Exactly(6));

            _trackedDownload.State.Should().Be(TrackedDownloadState.Imported);
        }

        [Test]
        public void should_not_import_file_without_season_from_multi_season_download()
        {
            var badFile = Path.Combine(_root, "Friends.E02.1080p.BluRay.x264-GRP.mkv");
            _files.Add(badFile);

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeIssueFile(It.IsAny<IssueFile>(), It.Is<LocalIssue>(l => l.Path == badFile), It.IsAny<bool>()), Times.Never());

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeIssueFile(It.IsAny<IssueFile>(), It.IsAny<LocalIssue>(), It.IsAny<bool>()), Times.Exactly(6));
        }

        [Test]
        public void should_report_file_without_season_when_its_issues_are_missing_from_multi_season_download()
        {
            _files.RemoveAll(f => f.Contains("S03E02"));
            _files.Add(Path.Combine(_root, "Friends.E02.1080p.BluRay.x264-GRP.mkv"));

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);

            ExceptionVerification.ExpectedWarns(1);
            _trackedDownload.StatusMessages
                            .Should().Contain(m => m.Title.StartsWith("Friends.E02") &&
                                                   m.Messages.Any(x => x.Contains("multi-season pack")));
        }

        [Test]
        public void should_import_available_seasons_when_download_lists_more_seasons_than_newspaper_has()
        {
            _trackedDownload.DownloadItem.Title = "Friends.S01-S05.1080p.BluRay.x264-GRP";
            _trackedDownload.RemoteIssue.ParsedIssueInfo = Parser.Parser.ParseTitle(_trackedDownload.DownloadItem.Title);

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeIssueFile(It.IsAny<IssueFile>(), It.IsAny<LocalIssue>(), It.IsAny<bool>()), Times.Exactly(6));

            _trackedDownload.State.Should().Be(TrackedDownloadState.Imported);
        }

        [Test]
        public void should_not_replace_better_existing_files_from_multi_season_download()
        {
            foreach (var issue in _issues.Where(e => e.SeasonNumber == 1))
            {
                issue.IssueFileId = issue.Id;
                issue.IssueFile = new LazyLoaded<IssueFile>(new IssueFile { Id = issue.Id, Quality = new QualityModel(Quality.Bluray2160p) });
            }

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeIssueFile(It.IsAny<IssueFile>(), It.Is<LocalIssue>(l => l.Issues.Any(e => e.SeasonNumber == 1)), It.IsAny<bool>()), Times.Never());

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(s => s.UpgradeIssueFile(It.IsAny<IssueFile>(), It.IsAny<LocalIssue>(), It.IsAny<bool>()), Times.Exactly(4));

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
