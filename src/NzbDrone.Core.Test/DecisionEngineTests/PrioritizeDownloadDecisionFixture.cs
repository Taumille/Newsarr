using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class PrioritizeDownloadDecisionFixture : CoreTest<DownloadDecisionPriorizationService>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Usenet);

            _newspaper = Builder<Newspaper>.CreateNew()
                .With(e => e.Runtime = 60)
                .With(e => e.QualityProfile = new QualityProfile
                {
                    Items = Qualities.QualityFixture.GetDefaultQualities()
                })
                .Build();
        }

        private void GivenPreferredSize(QualityProfile qualityProfile, double? size)
        {
            foreach (var qualityOrGroup in qualityProfile.Items)
            {
                if (qualityOrGroup.Quality != null)
                {
                    qualityOrGroup.PreferredSize = size;
                }
                else
                {
                    qualityOrGroup.Items.ForEach(i => i.PreferredSize = size);
                }
            }
        }

        private Issue GivenIssue(int id)
        {
            return Builder<Issue>.CreateNew()
                            .With(e => e.Id = id)
                            .With(e => e.IssueNumber = id)
                            .With(e => e.Runtime = 0)
                            .Build();
        }

        private RemoteIssue GivenRemoteIssue(List<Issue> issues, QualityModel quality, Language language, int age = 0, long size = 0, DownloadProtocol downloadProtocol = DownloadProtocol.Usenet, int indexerPriority = 25)
        {
            var remoteIssue = new RemoteIssue();
            remoteIssue.ParsedIssueInfo = new ParsedIssueInfo();
            remoteIssue.ParsedIssueInfo.Quality = quality;
            remoteIssue.ParsedIssueInfo.Languages = new List<Language> { language };

            remoteIssue.Issues = new List<Issue>();
            remoteIssue.Issues.AddRange(issues);

            remoteIssue.Release = new ReleaseInfo();
            remoteIssue.Release.PublishDate = DateTime.Now.AddDays(-age);
            remoteIssue.Release.Size = size;
            remoteIssue.Release.DownloadProtocol = downloadProtocol;
            remoteIssue.Release.IndexerPriority = indexerPriority;

            remoteIssue.Newspaper = _newspaper;

            return remoteIssue;
        }

        private void GivenPreferredDownloadProtocol(DownloadProtocol downloadProtocol)
        {
            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new DelayProfile
                  {
                      PreferredProtocol = downloadProtocol
                  });
        }

        [Test]
        public void should_put_reals_before_non_reals()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p, new Revision(version: 1, real: 0)), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p, new Revision(version: 1, real: 1)), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Revision.Real.Should().Be(1);
        }

        [Test]
        public void should_put_propers_before_non_propers()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p, new Revision(version: 1)), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p, new Revision(version: 2)), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_put_higher_quality_before_lower()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.SDTV), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Quality.Should().Be(Quality.HDTV720p);
        }

        [Test]
        public void should_order_by_lowest_number_of_issues()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(2) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Issues.First().IssueNumber.Should().Be(1);
        }

        [Test]
        public void should_order_by_lowest_number_of_issues_with_multiple_issues()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(2), GivenIssue(3) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1), GivenIssue(2) }, new QualityModel(Quality.HDTV720p), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Issues.First().IssueNumber.Should().Be(1);
        }

        [Test]
        public void should_order_by_age_then_largest_rounded_to_200mb()
        {
            var remoteIssueSd = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.SDTV), Language.English, size: 100.Megabytes(), age: 1);
            var remoteIssueHdSmallOld = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 1200.Megabytes(), age: 1000);
            var remoteIssueSmallYoung = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 1250.Megabytes(), age: 10);
            var remoteIssueHdLargeYoung = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 3000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssueSd));
            decisions.Add(new DownloadDecision(remoteIssueHdSmallOld));
            decisions.Add(new DownloadDecision(remoteIssueSmallYoung));
            decisions.Add(new DownloadDecision(remoteIssueHdLargeYoung));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Should().Be(remoteIssueHdLargeYoung);
        }

        [Test]
        public void should_order_by_closest_to_preferred_size_if_both_under()
        {
            // 200 MB/Min * 60 Min Runtime = 12000 MB
            GivenPreferredSize(_newspaper.QualityProfile.Value, 200);

            var remoteIssueSmall = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 1200.Megabytes(), age: 1);
            var remoteIssueLarge = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 10000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssueSmall));
            decisions.Add(new DownloadDecision(remoteIssueLarge));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Should().Be(remoteIssueLarge);
        }

        [Test]
        public void should_order_by_closest_to_preferred_size_if_preferred_is_in_between()
        {
            // 46 MB/Min * 60 Min Runtime = 6900 MB
            GivenPreferredSize(_newspaper.QualityProfile.Value, 46);

            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 500.Megabytes(), age: 1);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 2000.Megabytes(), age: 1);
            var remoteIssue3 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 3000.Megabytes(), age: 1);
            var remoteIssue4 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 5000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));
            decisions.Add(new DownloadDecision(remoteIssue3));
            decisions.Add(new DownloadDecision(remoteIssue4));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Should().Be(remoteIssue3);
        }

        [Test]
        public void should_order_by_closest_to_preferred_size_of_the_whole_release()
        {
            // 46 MB/Min * (10 issues * 60 Min Runtime) = 27600 MB
            GivenPreferredSize(_newspaper.QualityProfile.Value, 46);

            var issues = Builder<Issue>.CreateListOfSize(10)
                                           .All()
                                           .With(e => e.Runtime = 60)
                                           .Build()
                                           .ToList();

            var remoteIssueSmall = GivenRemoteIssue(issues, new QualityModel(Quality.HDTV720p), Language.English, size: 12000.Megabytes(), age: 1);
            var remoteIssueLarge = GivenRemoteIssue(issues, new QualityModel(Quality.HDTV720p), Language.English, size: 26000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssueSmall));
            decisions.Add(new DownloadDecision(remoteIssueLarge));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Should().Be(remoteIssueLarge);
        }

        [Test]
        public void should_order_by_youngest()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, age: 10);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, age: 5);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Should().Be(remoteIssue2);
        }

        [Test]
        public void should_not_throw_if_no_issues_are_found()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 500.Megabytes());
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, size: 500.Megabytes());

            remoteIssue1.Issues = new List<Issue>();

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            Subject.PrioritizeDecisions(decisions);
        }

        [Test]
        public void should_put_usenet_above_torrent_when_usenet_is_preferred()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Usenet);

            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, downloadProtocol: DownloadProtocol.Torrent);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, downloadProtocol: DownloadProtocol.Usenet);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Release.DownloadProtocol.Should().Be(DownloadProtocol.Usenet);
        }

        [Test]
        public void should_put_torrent_above_usenet_when_torrent_is_preferred()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Torrent);

            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, downloadProtocol: DownloadProtocol.Torrent);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English, downloadProtocol: DownloadProtocol.Usenet);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Release.DownloadProtocol.Should().Be(DownloadProtocol.Torrent);
        }

        [Test]
        public void should_prefer_season_pack_above_single_issue()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1), GivenIssue(2) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            remoteIssue1.ParsedIssueInfo.FullSeason = true;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.FullSeason.Should().BeTrue();
        }

        [Test]
        public void should_prefer_multiissue_over_single_issue_for_anime()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1), GivenIssue(2) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            remoteIssue1.Newspaper.NewspaperType = NewspaperTypes.Anime;
            remoteIssue2.Newspaper.NewspaperType = NewspaperTypes.Anime;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Issues.Count.Should().Be(remoteIssue1.Issues.Count);
        }

        [Test]
        public void should_prefer_single_issue_over_multi_issue_for_non_anime()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1), GivenIssue(2) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Issues.Count.Should().Be(remoteIssue2.Issues.Count);
        }

        [Test]
        public void should_prefer_releases_with_more_seeders()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 100;

            remoteIssue1.Release = torrentInfo1;
            remoteIssue2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteIssue.Release).Seeders.Should().Be(torrentInfo2.Seeders);
        }

        [Test]
        public void should_prefer_releases_with_more_peers_given_equal_number_of_seeds()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 10;
            torrentInfo1.Peers = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Peers = 100;

            remoteIssue1.Release = torrentInfo1;
            remoteIssue2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteIssue.Release).Peers.Should().Be(torrentInfo2.Peers);
        }

        [Test]
        public void should_prefer_releases_with_more_peers_no_seeds()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 0;
            torrentInfo1.Peers = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 0;
            torrentInfo2.Peers = 100;

            remoteIssue1.Release = torrentInfo1;
            remoteIssue2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteIssue.Release).Peers.Should().Be(torrentInfo2.Peers);
        }

        [Test]
        public void should_prefer_first_release_if_peers_and_size_are_too_similar()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 1000;
            torrentInfo1.Peers = 10;
            torrentInfo1.Size = 200.Megabytes();

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 1100;
            torrentInfo2.Peers = 10;
            torrentInfo1.Size = 250.Megabytes();

            remoteIssue1.Release = torrentInfo1;
            remoteIssue2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteIssue.Release).Should().Be(torrentInfo1);
        }

        [Test]
        public void should_prefer_first_release_if_age_and_size_are_too_similar()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.English);

            remoteIssue1.Release.PublishDate = DateTime.UtcNow.AddDays(-100);
            remoteIssue1.Release.Size = 200.Megabytes();

            remoteIssue2.Release.PublishDate = DateTime.UtcNow.AddDays(-150);
            remoteIssue2.Release.Size = 250.Megabytes();

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Release.Should().Be(remoteIssue1.Release);
        }

        [Test]
        public void should_prefer_quality_over_the_number_of_peers()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.Bluray1080p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.SDTV), Language.English);

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 100;
            torrentInfo1.Peers = 10;
            torrentInfo1.Size = 200.Megabytes();

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 1100;
            torrentInfo2.Peers = 10;
            torrentInfo1.Size = 250.Megabytes();

            remoteIssue1.Release = torrentInfo1;
            remoteIssue2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteIssue.Release).Should().Be(torrentInfo1);
        }

        [Test]
        public void should_put_higher_quality_before_lower_always()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.SDTV), Language.French);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p), Language.German);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Quality.Should().Be(Quality.HDTV720p);
        }

        [Test]
        public void should_prefer_higher_score_over_lower_score()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p), Language.English);

            remoteIssue1.CustomFormatScore = 10;
            remoteIssue2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void should_prefer_proper_over_score_when_download_propers_is_prefer_and_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.PreferAndUpgrade);

            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(2)), Language.English);

            remoteIssue1.CustomFormatScore = 10;
            remoteIssue2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_prefer_proper_over_score_when_download_propers_is_do_not_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotUpgrade);

            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(2)), Language.English);

            remoteIssue1.CustomFormatScore = 10;
            remoteIssue2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_prefer_score_over_proper_when_download_propers_is_do_not_prefer()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(2)), Language.English);

            remoteIssue1.CustomFormatScore = 10;
            remoteIssue2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Quality.Should().Be(Quality.WEBDL1080p);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Revision.Version.Should().Be(1);
            qualifiedReports.First().RemoteIssue.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void should_prefer_score_over_real_when_download_propers_is_do_not_prefer()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1, 0)), Language.English);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1, 1)), Language.English);

            remoteIssue1.CustomFormatScore = 10;
            remoteIssue2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteIssue1));
            decisions.Add(new DownloadDecision(remoteIssue2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Quality.Should().Be(Quality.WEBDL1080p);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Revision.Version.Should().Be(1);
            qualifiedReports.First().RemoteIssue.ParsedIssueInfo.Quality.Revision.Real.Should().Be(0);
            qualifiedReports.First().RemoteIssue.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void sort_download_decisions_based_on_indexer_priority()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English, indexerPriority: 25);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English, indexerPriority: 50);
            var remoteIssue3 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English, indexerPriority: 1);

            var decisions = new List<DownloadDecision>();
            decisions.AddRange(new[] { new DownloadDecision(remoteIssue1), new DownloadDecision(remoteIssue2), new DownloadDecision(remoteIssue3) });

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Should().Be(remoteIssue3);
            qualifiedReports.Skip(1).First().RemoteIssue.Should().Be(remoteIssue1);
            qualifiedReports.Last().RemoteIssue.Should().Be(remoteIssue2);
        }

        [Test]
        public void ensure_download_decisions_indexer_priority_is_not_perfered_over_quality()
        {
            var remoteIssue1 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.HDTV720p, new Revision(1)), Language.English, indexerPriority: 25);
            var remoteIssue2 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English, indexerPriority: 50);
            var remoteIssue3 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.SDTV, new Revision(1)), Language.English, indexerPriority: 1);
            var remoteIssue4 = GivenRemoteIssue(new List<Issue> { GivenIssue(1) }, new QualityModel(Quality.WEBDL1080p, new Revision(1)), Language.English, indexerPriority: 25);

            var decisions = new List<DownloadDecision>();
            decisions.AddRange(new[] { new DownloadDecision(remoteIssue1), new DownloadDecision(remoteIssue2), new DownloadDecision(remoteIssue3), new DownloadDecision(remoteIssue4) });

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteIssue.Should().Be(remoteIssue4);
            qualifiedReports.Skip(1).First().RemoteIssue.Should().Be(remoteIssue2);
            qualifiedReports.Skip(2).First().RemoteIssue.Should().Be(remoteIssue1);
            qualifiedReports.Last().RemoteIssue.Should().Be(remoteIssue3);
        }
    }
}
