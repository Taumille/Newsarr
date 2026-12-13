using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Download.CompletedDownloadServiceTests
{
    [TestFixture]
    public class ImportFixture : CoreTest<CompletedDownloadService>
    {
        private TrackedDownload _trackedDownload;
        private Issue _issue1;
        private Issue _issue2;
        private Issue _issue3;

        [SetUp]
        public void Setup()
        {
            _issue1 = new Issue { Id = 1, SeasonNumber = 1, IssueNumber = 1 };
            _issue2 = new Issue { Id = 2, SeasonNumber = 1, IssueNumber = 2 };
            _issue3 = new Issue { Id = 2, SeasonNumber = 1, IssueNumber = 3 };

            var completed = Builder<DownloadClientItem>.CreateNew()
                                                    .With(h => h.Status = DownloadItemStatus.Completed)
                                                    .With(h => h.OutputPath = new OsPath(@"C:\DropFolder\MyDownload".AsOsAgnostic()))
                                                    .With(h => h.Title = "Drone.S01E01.HDTV")
                                                    .Build();

            var remoteIssue = BuildRemoteIssue();

            _trackedDownload = Builder<TrackedDownload>.CreateNew()
                    .With(c => c.State = TrackedDownloadState.Downloading)
                    .With(c => c.DownloadItem = completed)
                    .With(c => c.RemoteIssue = remoteIssue)
                    .Build();

            Mocker.GetMock<IDownloadClient>()
              .SetupGet(c => c.Definition)
              .Returns(new DownloadClientDefinition { Id = 1, Name = "testClient" });

            Mocker.GetMock<IProvideDownloadClient>()
                  .Setup(c => c.Get(It.IsAny<int>()))
                  .Returns(Mocker.GetMock<IDownloadClient>().Object);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.MostRecentForDownloadId(_trackedDownload.DownloadItem.DownloadId))
                  .Returns(new IssueHistory());

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetNewspaperMatch("Drone.S01E01.HDTV"))
                  .Returns(new FindNewspaperResult(remoteIssue.Newspaper, NewspaperMatchType.Title));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<IssueHistory>());

            Mocker.GetMock<IProvideImportItemService>()
                  .Setup(s => s.ProvideImportItem(It.IsAny<DownloadClientItem>(), It.IsAny<DownloadClientItem>()))
                  .Returns<DownloadClientItem, DownloadClientItem>((i, p) => i);

            Mocker.GetMock<IIssueService>()
                .Setup(s => s.GetIssues(It.IsAny<IEnumerable<int>>()))
                .Returns(new List<Issue>());
        }

        private RemoteIssue BuildRemoteIssue()
        {
            return new RemoteIssue
            {
                Newspaper = new Newspaper(),
                Issues = new List<Issue>
                {
                    _issue1
                }
            };
        }

        private void GivenABadlyNamedDownload()
        {
            _trackedDownload.DownloadItem.DownloadId = "1234";
            _trackedDownload.DownloadItem.Title = "Droned Pilot"; // Set a badly named download
            Mocker.GetMock<IHistoryService>()
               .Setup(s => s.MostRecentForDownloadId(It.Is<string>(i => i == "1234")))
               .Returns(new IssueHistory() { SourceTitle = "Droned S01E01" });

            Mocker.GetMock<IParsingService>()
               .Setup(s => s.GetNewspaperMatch(It.IsAny<string>()))
               .Returns(new FindNewspaperResult((Newspaper)null, NewspaperMatchType.Title));

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetNewspaperMatch("Droned S01E01"))
                .Returns(new FindNewspaperResult(BuildRemoteIssue().Newspaper, NewspaperMatchType.Title));
        }

        private List<Issue> GivenMultiSeasonDownload()
        {
            _trackedDownload.DownloadItem.Title = "Drone.S01-S03.1080p.BluRay";

            var issues = Enumerable.Range(1, 3)
                .SelectMany(s => Enumerable.Range(1, 2).Select(e => new Issue { Id = (s * 10) + e, SeasonNumber = s, IssueNumber = e }))
                .ToList();

            _trackedDownload.RemoteIssue.ParsedIssueInfo = Parser.Parser.ParseTitle(_trackedDownload.DownloadItem.Title);
            _trackedDownload.RemoteIssue.Issues = issues;

            return issues;
        }

        private void GivenImportedIssues(IEnumerable<Issue> issues)
        {
            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(issues.Select(e => new ImportResult(
                          new ImportDecision(
                              new LocalIssue { Path = $@"C:\TestPath\Droned.S{e.SeasonNumber:00}E{e.IssueNumber:00}.mkv", Issues = new List<Issue> { e } })))
                      .ToList());
        }

        private void GivenNewspaperMatch()
        {
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetNewspaperMatch(It.IsAny<string>()))
                  .Returns(new FindNewspaperResult(_trackedDownload.RemoteIssue.Newspaper, NewspaperMatchType.Title));
        }

        [Test]
        public void should_not_mark_as_imported_if_all_files_were_rejected()
        {
            Mocker.GetMock<IDownloadedIssuesImportService>()
                .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                .Returns(new List<ImportResult>
                {
                    new ImportResult(
                        new ImportDecision(
                            new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv", Issues = { _issue1 } },
                            new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")),
                        "Test Failure"),

                    new ImportResult(
                        new ImportDecision(
                            new LocalIssue { Path = @"C:\TestPath\Droned.S01E02.mkv", Issues = { _issue2 } },
                            new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")),
                        "Test Failure")
                });

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent<DownloadCompletedEvent>(It.IsAny<DownloadCompletedEvent>()), Times.Never());

            AssertNotImported();
        }

        [Test]
        public void should_not_mark_as_imported_if_no_issues_were_parsed()
        {
            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision(
                                       new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv", Issues = { _issue1 } }, new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")),
                                   "Test Failure"),

                               new ImportResult(
                                   new ImportDecision(
                                       new LocalIssue { Path = @"C:\TestPath\Droned.S01E02.mkv", Issues = { _issue2 } }, new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")),
                                   "Test Failure")
                           });

            _trackedDownload.RemoteIssue.Issues.Clear();

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_not_mark_as_imported_if_all_files_were_skipped()
        {
            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv", Issues = { _issue1 } }), "Test Failure"),
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E02.mkv", Issues = { _issue2 } }), "Test Failure")
                           });

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_not_mark_as_imported_if_some_of_issues_were_not_imported()
        {
            _trackedDownload.RemoteIssue.Issues = new List<Issue>
            {
                new Issue(),
                new Issue(),
                new Issue()
            };

            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv" })),
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure"),
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure")
                           });

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<IssueHistory>());

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_not_mark_as_imported_if_some_of_issues_were_not_imported_including_history()
        {
            _trackedDownload.RemoteIssue.Issues = new List<Issue>
                                                      {
                                                          new Issue(),
                                                          new Issue(),
                                                          new Issue()
                                                      };

            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv" })),
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure"),
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure")
                           });

            var history = Builder<IssueHistory>.CreateListOfSize(2)
                                                  .BuildList();

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(history);

            Mocker.GetMock<ITrackedDownloadAlreadyImported>()
                  .Setup(s => s.IsImported(_trackedDownload, history))
                  .Returns(true);

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_mark_as_imported_if_all_issues_were_imported()
        {
            var issue1 = new Issue { Id = 1 };
            var issue2 = new Issue { Id = 2 };
            _trackedDownload.RemoteIssue.Issues = new List<Issue> { issue1, issue2 };

            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision(
                                       new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv", Issues = new List<Issue> { issue1 } })),

                               new ImportResult(
                                   new ImportDecision(
                                       new LocalIssue { Path = @"C:\TestPath\Droned.S01E02.mkv", Issues = new List<Issue> { issue2 } }))
                           });

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_mark_as_imported_if_all_issues_were_imported_including_history()
        {
            var issue1 = new Issue { Id = 1 };
            var issue2 = new Issue { Id = 2 };
            _trackedDownload.RemoteIssue.Issues = new List<Issue> { issue1, issue2 };

            Mocker.GetMock<IDownloadedIssuesImportService>()
                .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                .Returns(
                    new List<ImportResult>
                    {
                        new ImportResult(
                            new ImportDecision(
                                new LocalIssue
                                {
                                    Path = @"C:\TestPath\Droned.S01E01.mkv", Issues = new List<Issue> { issue1 }
                                })),

                        new ImportResult(
                            new ImportDecision(
                                new LocalIssue
                                {
                                    Path = @"C:\TestPath\Droned.S01E02.mkv", Issues = new List<Issue> { issue2 }
                                }),
                            "Test Failure")
                    });

            var history = Builder<IssueHistory>.CreateListOfSize(2)
                                                  .BuildList();

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(history);

            Mocker.GetMock<ITrackedDownloadAlreadyImported>()
                  .Setup(s => s.IsImported(It.IsAny<TrackedDownload>(), It.IsAny<List<IssueHistory>>()))
                  .Returns(true);

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_not_mark_multi_season_download_as_imported_if_only_first_season_was_imported()
        {
            var issues = GivenMultiSeasonDownload();

            GivenImportedIssues(issues.Where(e => e.SeasonNumber == 1));

            Subject.Import(_trackedDownload);

            AssertNotImported();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_mark_multi_season_download_as_imported_if_all_seasons_were_imported()
        {
            var issues = GivenMultiSeasonDownload();

            GivenImportedIssues(issues);

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_mark_as_imported_if_double_issue_file_is_imported()
        {
            var issue1 = new Issue { Id = 1 };
            var issue2 = new Issue { Id = 2 };
            _trackedDownload.RemoteIssue.Issues = new List<Issue> { issue1, issue2 };

            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision(
                                       new LocalIssue { Path = @"C:\TestPath\Droned.S01E01-E02.mkv", Issues = new List<Issue> { issue1, issue2 } }))
                           });

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_mark_as_imported_if_all_issues_were_imported_but_extra_files_were_not()
        {
            GivenNewspaperMatch();

            _trackedDownload.RemoteIssue.Issues = new List<Issue>
                                                      {
                                                          new Issue()
                                                      };

            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv", Issues = _trackedDownload.RemoteIssue.Issues })),
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure")
                           });

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_mark_as_imported_if_the_download_can_be_tracked_using_the_source_newspaperid()
        {
            GivenABadlyNamedDownload();

            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv", Issues = _trackedDownload.RemoteIssue.Issues }))
                           });

            Mocker.GetMock<INewspaperService>()
                  .Setup(v => v.GetNewspaper(It.IsAny<int>()))
                  .Returns(BuildRemoteIssue().Newspaper);

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_block_import_and_publish_manual_interaction_event_for_dangerous_file_that_is_not_failed()
        {
            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision(
                                       new LocalIssue { Path = @"C:\TestPath\Droned.exe", Issues = { _issue1 } },
                                       new ImportRejection(ImportRejectionReason.DangerousFile, "Caution: Found potentially dangerous file with extension: .exe")),
                                   "Caution: Found potentially dangerous file with extension: .exe")
                           });

            Mocker.GetMock<IRejectedImportService>()
                  .Setup(s => s.Process(It.IsAny<TrackedDownload>(), It.IsAny<ImportResult>()))
                  .Callback<TrackedDownload, ImportResult>((td, ir) => td.Warn(new TrackedDownloadStatusMessage(td.DownloadItem.Title, ir.Errors)))
                  .Returns(true);

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<ManualInteractionRequiredEvent>()), Times.Once());
        }

        [Test]
        public void should_fail_download_when_nothing_was_imported_and_download_client_reports_a_rejected_file()
        {
            GivenNoFilesToImport();
            GivenDownloadClientFiles("Drone.S01E01.HDTV/Drone.S01E01.HDTV.bat");

            Mocker.GetMock<IRejectedFileExtensionService>()
                  .Setup(s => s.GetRejection(It.IsAny<IEnumerable<string>>()))
                  .Returns(new ImportRejection(ImportRejectionReason.ExecutableFile, "Caution: Found executable file with extension: .bat"));

            Mocker.GetMock<IRejectedImportService>()
                  .Setup(s => s.Process(It.IsAny<TrackedDownload>(), It.IsAny<ImportResult>()))
                  .Callback<TrackedDownload, ImportResult>((td, _) => td.Fail())
                  .Returns(true);

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.FailedPending);
            _trackedDownload.DownloadItem.CanBeRemoved.Should().BeTrue();
        }

        [Test]
        public void should_block_import_when_download_client_reports_a_rejected_file_that_is_not_failed()
        {
            GivenNoFilesToImport();
            GivenDownloadClientFiles("Drone.S01E01.HDTV/Drone.S01E01.HDTV.bat");

            Mocker.GetMock<IRejectedFileExtensionService>()
                  .Setup(s => s.GetRejection(It.IsAny<IEnumerable<string>>()))
                  .Returns(new ImportRejection(ImportRejectionReason.ExecutableFile, "Caution: Found executable file with extension: .bat"));

            Mocker.GetMock<IRejectedImportService>()
                  .Setup(s => s.Process(It.IsAny<TrackedDownload>(), It.IsAny<ImportResult>()))
                  .Callback<TrackedDownload, ImportResult>((td, ir) => td.Warn(new TrackedDownloadStatusMessage(td.DownloadItem.Title, ir.Errors)))
                  .Returns(true);

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<ManualInteractionRequiredEvent>()), Times.Once());
        }

        [Test]
        public void should_warn_when_nothing_was_imported_and_download_client_files_are_not_rejected()
        {
            GivenNoFilesToImport();
            GivenDownloadClientFiles("Drone.S01E01.HDTV/Drone.S01E01.HDTV.mkv");

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportPending);
            _trackedDownload.Status.Should().Be(TrackedDownloadStatus.Warning);

            Mocker.GetMock<IRejectedImportService>()
                  .Verify(v => v.Process(It.IsAny<TrackedDownload>(), It.IsAny<ImportResult>()), Times.Never());
        }

        [Test]
        public void should_warn_when_download_client_reports_a_rejected_file_that_is_not_processed()
        {
            GivenNoFilesToImport();
            GivenDownloadClientFiles("Drone.S01E01.HDTV/Drone.S01E01.HDTV.bat");

            _trackedDownload.RemoteIssue.Release = null;

            Mocker.GetMock<IRejectedFileExtensionService>()
                  .Setup(s => s.GetRejection(It.IsAny<IEnumerable<string>>()))
                  .Returns(new ImportRejection(ImportRejectionReason.ExecutableFile, "Caution: Found executable file with extension: .bat"));

            Mocker.GetMock<IRejectedImportService>()
                  .Setup(s => s.Process(It.IsAny<TrackedDownload>(), It.IsAny<ImportResult>()))
                  .Returns(false);

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportPending);
            _trackedDownload.Status.Should().Be(TrackedDownloadStatus.Warning);
        }

        [Test]
        public void should_not_check_download_client_files_when_files_were_imported()
        {
            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision(new LocalIssue { Path = @"C:\TestPath\Droned.S01E01.mkv", Issues = new List<Issue> { _issue1 } }))
                           });

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IDownloadClient>()
                  .Verify(v => v.GetFiles(It.IsAny<DownloadClientItem>()), Times.Never());
        }

        private void GivenNoFilesToImport()
        {
            Mocker.GetMock<IDownloadedIssuesImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Newspaper>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>());
        }

        private void GivenDownloadClientFiles(params string[] files)
        {
            Mocker.GetMock<IDownloadClient>()
                  .Setup(v => v.GetFiles(It.IsAny<DownloadClientItem>()))
                  .Returns(files.Select(f => new DownloadClientFile { RelativePath = f }).ToList());
        }

        private void AssertNotImported()
        {
            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<DownloadCompletedEvent>()), Times.Never());

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportBlocked);
        }

        private void AssertImported()
        {
            Mocker.GetMock<IDownloadedIssuesImportService>()
                .Verify(v => v.ProcessPath(_trackedDownload.DownloadItem.OutputPath.FullPath, ImportMode.Auto, _trackedDownload.RemoteIssue.Newspaper, _trackedDownload.DownloadItem), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<DownloadCompletedEvent>()), Times.Once());

            _trackedDownload.State.Should().Be(TrackedDownloadState.Imported);
        }
    }
}
