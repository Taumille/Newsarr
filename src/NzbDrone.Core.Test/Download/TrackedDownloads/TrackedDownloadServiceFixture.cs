using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.TorrentRss;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class TrackedDownloadServiceFixture : CoreTest<TrackedDownloadService>
    {
        private void GivenDownloadHistory()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([
                    new IssueHistory()
                    {
                        DownloadId = "35238",
                        SourceTitle = "TV Newspaper S01",
                        NewspaperId = 5,
                        IssueId = 4
                    }
                ]);
        }

        [Test]
        public void should_track_downloads_using_the_source_title_if_it_cannot_be_found_using_the_download_title()
        {
            GivenDownloadHistory();

            var remoteIssue = new RemoteIssue
            {
                Newspaper = new Newspaper() { Id = 5 },
                Issues = [new Issue { Id = 4 }],
                ParsedIssueInfo = new ParsedIssueInfo()
                {
                    NewspaperTitle = "TV Newspaper",
                    SeasonNumbers = [1]
                },
                MappedSeasonNumber = 1
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedIssueInfo>(i => i.SeasonNumbers.Contains(1) && i.NewspaperTitle == "TV Newspaper"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(remoteIssue);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "The torrent release folder",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteIssue.Should().NotBeNull();
            trackedDownload.RemoteIssue.Newspaper.Should().NotBeNull();
            trackedDownload.RemoteIssue.Newspaper.Id.Should().Be(5);
            trackedDownload.RemoteIssue.Issues.First().Id.Should().Be(4);
            trackedDownload.RemoteIssue.ParsedIssueInfo.SeasonNumbers.Should().Equal(1);
            trackedDownload.RemoteIssue.MappedSeasonNumber.Should().Be(1);
        }

        [Test]
        public void should_set_indexer()
        {
            var issueHistory = new IssueHistory()
            {
                DownloadId = "35238",
                SourceTitle = "TV Newspaper S01",
                NewspaperId = 5,
                IssueId = 4,
                EventType = IssueHistoryEventType.Grabbed,
            };
            issueHistory.Data.Add("indexer", "MyIndexer (Prowlarr)");
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([
                    issueHistory
                ]);

            var indexerDefinition = new IndexerDefinition
            {
                Id = 1,
                Name = "MyIndexer (Prowlarr)",
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.French.Id } }
            };
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Get(indexerDefinition.Id))
                .Returns(indexerDefinition);
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.All())
                .Returns([indexerDefinition]);

            var remoteIssue = new RemoteIssue
            {
                Newspaper = new Newspaper() { Id = 5 },
                Issues = [new Issue { Id = 4 }],
                ParsedIssueInfo = new ParsedIssueInfo()
                {
                    NewspaperTitle = "TV Newspaper",
                    SeasonNumbers = [1]
                },
                MappedSeasonNumber = 1
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                .Returns(remoteIssue);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "TV.Newspaper.S01.MULTi.1080p.WEB.H265-RlsGroup",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteIssue.Should().NotBeNull();
            trackedDownload.RemoteIssue.Release.Should().NotBeNull();
            trackedDownload.RemoteIssue.Release.Indexer.Should().Be("MyIndexer (Prowlarr)");
        }

        [Test]
        public void should_parse_as_special_when_source_title_parsing_fails()
        {
            var remoteIssue = new RemoteIssue
            {
                Newspaper = new Newspaper() { Id = 5 },
                Issues = [new Issue { Id = 4 }],
                ParsedIssueInfo = new ParsedIssueInfo()
                {
                    NewspaperTitle = "TV Newspaper",
                    SeasonNumbers = [0],
                    IssueNumbers = [1]
                },
                MappedSeasonNumber = 0
            };

            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([
                    new IssueHistory()
                    {
                        DownloadId = "35238",
                        SourceTitle = "TV Newspaper Special",
                        NewspaperId = 5,
                        IssueId = 4
                    }
                ]);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedIssueInfo>(i => i.SeasonNumbers.Contains(0) && i.NewspaperTitle == "TV Newspaper"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(remoteIssue);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.ParseSpecialIssueTitle(It.IsAny<ParsedIssueInfo>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(remoteIssue.ParsedIssueInfo);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "The torrent release folder",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteIssue.Should().NotBeNull();
            trackedDownload.RemoteIssue.Newspaper.Should().NotBeNull();
            trackedDownload.RemoteIssue.Newspaper.Id.Should().Be(5);
            trackedDownload.RemoteIssue.Issues.First().Id.Should().Be(4);
            trackedDownload.RemoteIssue.ParsedIssueInfo.SeasonNumbers.Should().Equal(0);
            trackedDownload.RemoteIssue.MappedSeasonNumber.Should().Be(0);
        }

        [Test]
        public void should_unmap_tracked_download_if_issue_deleted()
        {
            GivenDownloadHistory();

            var remoteIssue = new RemoteIssue
                                {
                                    Newspaper = new Newspaper() { Id = 5 },
                                    Issues = [new Issue { Id = 4 }],
                                    ParsedIssueInfo = new ParsedIssueInfo()
                                                        {
                                                            NewspaperTitle = "TV Newspaper",
                                                            SeasonNumbers = [1],
                                                            IssueNumbers = new[] { 1 }
                                                        },
                                    MappedSeasonNumber = 0
                                };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(remoteIssue);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "TV Newspaper - S01E01",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                                     {
                                         Id = 1,
                                         Type = "Blackhole",
                                         Name = "Blackhole Client",
                                         Protocol = DownloadProtocol.Torrent
                                     }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(default(RemoteIssue));

            Subject.Handle(new IssueInfoRefreshedEvent(remoteIssue.Newspaper, new List<Issue>(), new List<Issue>(), remoteIssue.Issues));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteIssue.Should().BeNull();
        }

        [Test]
        public void should_not_throw_when_processing_deleted_issues()
        {
            GivenDownloadHistory();

            var remoteIssue = new RemoteIssue
            {
                Newspaper = new Newspaper() { Id = 5 },
                Issues = [new Issue { Id = 4 }],
                ParsedIssueInfo = new ParsedIssueInfo()
                {
                    NewspaperTitle = "TV Newspaper",
                    SeasonNumbers = [1],
                    IssueNumbers = [1]
                },
                MappedSeasonNumber = 0
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(default(RemoteIssue));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "TV Newspaper - S01E01",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Id = 1,
                    Type = "Blackhole",
                    Name = "Blackhole Client",
                    Protocol = DownloadProtocol.Torrent
                }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(default(RemoteIssue));

            Subject.Handle(new IssueInfoRefreshedEvent(remoteIssue.Newspaper, new List<Issue>(), new List<Issue>(), remoteIssue.Issues));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteIssue.Should().BeNull();
        }

        [Test]
        public void should_not_throw_when_processing_deleted_newspaper()
        {
            GivenDownloadHistory();

            var remoteIssue = new RemoteIssue
            {
                Newspaper = new Newspaper() { Id = 5 },
                Issues = [new Issue { Id = 4 }],
                ParsedIssueInfo = new ParsedIssueInfo()
                {
                    NewspaperTitle = "TV Newspaper",
                    SeasonNumbers = [1],
                    IssueNumbers = [1]
                },
                MappedSeasonNumber = 0
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(default(RemoteIssue));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "TV Newspaper - S01E01",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Id = 1,
                    Type = "Blackhole",
                    Name = "Blackhole Client",
                    Protocol = DownloadProtocol.Torrent
                }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(default(RemoteIssue));

            Subject.Handle(new NewspaperDeletedEvent([remoteIssue.Newspaper], true, true));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteIssue.Should().BeNull();
        }

        [Test]
        public void should_retrack_as_downloading_when_grabbed_again_after_being_imported()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([]);

            Mocker.GetMock<IDownloadHistoryService>()
                .Setup(s => s.GetLatestDownloadHistoryItem(It.Is<string>(sr => sr == "35238")))
                .Returns(new DownloadHistory
                {
                    NewspaperId = 5,
                    EventType = DownloadHistoryEventType.DownloadImported,
                });

            var remoteIssue = new RemoteIssue
            {
                Newspaper = new Newspaper { Id = 5 },
                Issues = [new Issue { Id = 4 }],
                ParsedIssueInfo = new ParsedIssueInfo
                {
                    NewspaperTitle = "TV Newspaper",
                    SeasonNumbers = [1]
                },
                MappedSeasonNumber = 1
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.Is<ParsedIssueInfo>(i => i.SeasonNumbers.Contains(1) && i.NewspaperTitle == "TV Newspaper"), It.IsAny<Newspaper>()))
                .Returns(remoteIssue);

            var client = new DownloadClientDefinition
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "TV Newspaper - S01E01",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var imported = Subject.TrackDownload(client, item);
            imported.State.Should().Be(TrackedDownloadState.Imported);

            Subject.Handle(new IssueGrabbedEvent(remoteIssue) { DownloadId = "35238" });

            Mocker.GetMock<IDownloadHistoryService>()
                .Setup(s => s.GetLatestDownloadHistoryItem(It.Is<string>(sr => sr == "35238")))
                .Returns(new DownloadHistory
                {
                    NewspaperId = 5,
                    EventType = DownloadHistoryEventType.DownloadGrabbed,
                });

            var regrabbed = Subject.TrackDownload(client, item);
            regrabbed.State.Should().Be(TrackedDownloadState.Downloading);
        }

        [Test]
        public void should_track_downloads_using_the_newspaper_id_for_already_imported_downloads()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([]);

            Mocker.GetMock<IDownloadHistoryService>()
                .Setup(s => s.GetLatestDownloadHistoryItem(It.Is<string>(sr => sr == "35238")))
                .Returns(new DownloadHistory
                {
                    NewspaperId = 5,
                    EventType = DownloadHistoryEventType.DownloadImported,
                });

            var remoteIssue = new RemoteIssue
            {
                Newspaper = new Newspaper { Id = 5 },
                Issues = [new Issue { Id = 4 }],
                ParsedIssueInfo = new ParsedIssueInfo
                {
                    NewspaperTitle = "TV Newspaper",
                    SeasonNumbers = [1]
                },
                MappedSeasonNumber = 1
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.Is<ParsedIssueInfo>(i => i.SeasonNumbers.Contains(1) && i.NewspaperTitle == "TV Newspaper"), It.IsAny<Newspaper>()))
                .Returns(remoteIssue);

            var client = new DownloadClientDefinition
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "TV Newspaper - S01E01",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteIssue.Should().NotBeNull();
            trackedDownload.RemoteIssue.Newspaper.Should().NotBeNull();
            trackedDownload.RemoteIssue.Newspaper.Id.Should().Be(5);
            trackedDownload.RemoteIssue.Issues.First().Id.Should().Be(4);
            trackedDownload.RemoteIssue.ParsedIssueInfo.SeasonNumbers.Should().Equal(1);
            trackedDownload.RemoteIssue.MappedSeasonNumber.Should().Be(1);
        }

        [Test]
        public void should_stop_tracking_downloads_missing_from_their_download_client()
        {
            GivenTrackedDownload(1, "present");
            GivenTrackedDownload(1, "missing");
            GivenTrackedDownload(2, "other");

            Subject.StopTrackingMissing(1, new List<string> { "present" });

            Subject.Find("present").Should().NotBeNull();
            Subject.Find("missing").Should().BeNull();
            Subject.Find("other").Should().NotBeNull();
        }

        private void GivenTrackedDownload(int downloadClientId, string downloadId)
        {
            var client = new DownloadClientDefinition
            {
                Id = downloadClientId,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "Unparsable",
                DownloadId = downloadId,
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id
                }
            };

            Subject.TrackDownload(client, item);
        }

        private void GivenTrackedDownloadForNewspaper(Newspaper newspaper, List<Newspaper> ambiguousNewspaper = null)
        {
            GivenDownloadHistory();

            var remoteIssue = new RemoteIssue
                                {
                                    Newspaper = newspaper,
                                    AmbiguousNewspaper = ambiguousNewspaper ?? [],
                                    Issues = [new Issue { Id = 4 }],
                                    ParsedIssueInfo = new ParsedIssueInfo
                                                        {
                                                            NewspaperTitle = "TV Newspaper",
                                                            SeasonNumbers = [1],
                                                            IssueNumbers = new[] { 1 }
                                                        },
                                    MappedSeasonNumber = 1
                                };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(remoteIssue);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "TV Newspaper - S01E01",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                                     {
                                         Id = 1,
                                         Type = "Blackhole",
                                         Name = "Blackhole Client",
                                         Protocol = DownloadProtocol.Torrent
                                     }
            };

            Subject.TrackDownload(client, item);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(new RemoteIssue { Issues = [] });
        }

        [Test]
        public void should_refresh_ambiguous_tracked_download_when_one_of_its_newspaper_is_deleted()
        {
            var newspaper = new Newspaper { Id = 5, TvdbId = 81189 };
            var otherNewspaper = new Newspaper { Id = 6, TvdbId = 81190 };

            GivenTrackedDownloadForNewspaper(null, [newspaper, otherNewspaper]);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(new RemoteIssue { Newspaper = newspaper, Issues = [] });

            Subject.Handle(new NewspaperDeletedEvent([otherNewspaper], false, false));

            Subject.GetTrackedDownloads().First().RemoteIssue.Newspaper.Should().Be(newspaper);
        }

        [Test]
        public void should_refresh_tracked_download_when_added_newspaper_shares_its_title()
        {
            var newspaper = new Newspaper { Id = 5, TvdbId = 81189, CleanTitle = "tvnewspaper" };
            var addedNewspaper = new Newspaper { Id = 6, TvdbId = 81190, CleanTitle = "tvnewspaper" };

            GivenTrackedDownloadForNewspaper(newspaper);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), null))
                  .Returns(new RemoteIssue { AmbiguousNewspaper = [newspaper, addedNewspaper], Issues = [] });

            Subject.Handle(new NewspaperAddedEvent(addedNewspaper));

            var trackedDownload = Subject.GetTrackedDownloads().First();

            trackedDownload.RemoteIssue.Newspaper.Should().BeNull();
            trackedDownload.StatusMessages.Should().ContainSingle();
        }

        [Test]
        public void should_not_refresh_tracked_download_when_added_newspaper_has_a_different_title()
        {
            var newspaper = new Newspaper { Id = 5, TvdbId = 81189, CleanTitle = "tvnewspaper" };
            var addedNewspaper = new Newspaper { Id = 6, TvdbId = 81190, CleanTitle = "othertvnewspaper" };

            GivenTrackedDownloadForNewspaper(newspaper);

            Subject.Handle(new NewspaperAddedEvent(addedNewspaper));

            Subject.GetTrackedDownloads().First().RemoteIssue.Newspaper.Should().Be(newspaper);
        }
    }
}
