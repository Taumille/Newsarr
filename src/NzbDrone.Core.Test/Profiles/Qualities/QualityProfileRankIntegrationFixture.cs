using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Qualities
{
    [TestFixture]
    public class QualityProfileRankIntegrationFixture : DbTest
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IQualityProfileRepository>(Mocker.Resolve<QualityProfileRepository>());
            Mocker.SetConstant<IQualityProfileRankRepository>(Mocker.Resolve<QualityProfileRankRepository>());
            Mocker.SetConstant<IQualityProfileRankService>(Mocker.Resolve<QualityProfileRankService>());
            Mocker.SetConstant<IQualityProfileService>(Mocker.Resolve<QualityProfileService>());
        }

        [Test]
        public void quality_sort_orders_history_across_two_profiles_by_normalized_score()
        {
            var profileA = AddProfile("A", Quality.HDTV720p, Quality.SDTV, Quality.HDTV720p);
            var profileB = AddProfile("B", Quality.Bluray1080p, Quality.SDTV, Quality.HDTV720p, Quality.WEBDL1080p, Quality.Bluray1080p);

            var newspaperA = AddNewspaper("a", profileA.Id);
            var newspaperB = AddNewspaper("b", profileB.Id);

            var issueA = AddIssue(newspaperA.Id, 1, 1);
            var issueB1 = AddIssue(newspaperB.Id, 1, 1);
            var issueB2 = AddIssue(newspaperB.Id, 1, 2);

            Mocker.SetConstant<IHistoryRepository>(Mocker.Resolve<HistoryRepository>());

            InsertHistory(newspaperA.Id, issueA.Id, Quality.HDTV720p);
            InsertHistory(newspaperB.Id, issueB1.Id, Quality.HDTV720p);
            InsertHistory(newspaperB.Id, issueB2.Id, Quality.Bluray1080p);

            var spec = new PagingSpec<IssueHistory>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "quality",
                SortDirection = SortDirection.Ascending
            };

            var result = Mocker.Resolve<IHistoryRepository>().GetPaged(spec, null, null);

            var rows = result.Records
                .Select(r => (newspaperId: r.NewspaperId, qualityId: r.Quality.Quality.Id))
                .ToList();

            rows.Should().HaveCount(3);
            rows[0].Should().Be((newspaperB.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((newspaperA.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((newspaperB.Id, Quality.Bluray1080p.Id));
        }

        [Test]
        public void quality_sort_orders_blocklist_across_two_profiles_by_normalized_score()
        {
            var profileA = AddProfile("A", Quality.HDTV720p, Quality.SDTV, Quality.HDTV720p);
            var profileB = AddProfile("B", Quality.Bluray1080p, Quality.SDTV, Quality.HDTV720p, Quality.WEBDL1080p, Quality.Bluray1080p);

            var newspaperA = AddNewspaper("a", profileA.Id);
            var newspaperB = AddNewspaper("b", profileB.Id);

            InsertBlocklist(newspaperA.Id, Quality.HDTV720p);
            InsertBlocklist(newspaperB.Id, Quality.HDTV720p);
            InsertBlocklist(newspaperB.Id, Quality.Bluray1080p);

            var spec = new PagingSpec<Blocklist>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "quality",
                SortDirection = SortDirection.Ascending
            };

            var result = Mocker.Resolve<BlocklistRepository>().GetPaged(spec);

            var rows = result.Records
                .Select(b => (newspaperId: b.NewspaperId, qualityId: b.Quality.Quality.Id))
                .ToList();

            rows.Should().HaveCount(3);
            rows[0].Should().Be((newspaperB.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((newspaperA.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((newspaperB.Id, Quality.Bluray1080p.Id));
        }

        [Test]
        public void quality_sort_orders_cutoff_unmet_by_normalized_score()
        {
            var profile = AddProfile("A", Quality.Bluray1080p, Quality.SDTV, Quality.HDTV720p, Quality.WEBDL1080p, Quality.Bluray1080p);
            var newspaper = AddNewspaper("a", profile.Id);

            var sdFile = InsertIssueFile(Quality.SDTV);
            var hdFile = InsertIssueFile(Quality.HDTV720p);
            var webFile = InsertIssueFile(Quality.WEBDL1080p);

            AddIssue(newspaper.Id, 1, 1, sdFile.Id);
            AddIssue(newspaper.Id, 1, 2, hdFile.Id);
            AddIssue(newspaper.Id, 1, 3, webFile.Id);

            var qualitiesBelowCutoff = new List<QualitiesBelowCutoff>
            {
                new(profile.Id, new[] { Quality.SDTV.Id, Quality.HDTV720p.Id, Quality.WEBDL1080p.Id })
            };

            var spec = new PagingSpec<Issue>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "quality",
                SortDirection = SortDirection.Ascending
            };

            var result = Mocker.Resolve<IssueRepository>().IssuesWhereCutoffUnmet(spec, qualitiesBelowCutoff, false);

            result.Records.Select(e => e.IssueFileId)
                  .Should().Equal(sdFile.Id, hdFile.Id, webFile.Id);
        }

        private QualityProfile AddProfile(string name, Quality cutoff, params Quality[] qualities)
        {
            var profile = new QualityProfile
            {
                Name = name,
                Cutoff = cutoff.Id,
                Items = qualities.Select(q => new QualityProfileQualityItem { Quality = q, Allowed = true }).ToList()
            };

            Mocker.Resolve<IQualityProfileService>().Add(profile);

            return profile;
        }

        private Newspaper AddNewspaper(string slug, int profileId)
        {
            var newspaper = new Newspaper
            {
                Title = slug,
                CleanTitle = slug,
                SortTitle = slug,
                TitleSlug = slug,
                Path = $"/newspaper/{slug}",
                TvdbId = RandomNumber,
                QualityProfileId = profileId
            };

            newspaper.Id = Db.Insert(newspaper).Id;

            return newspaper;
        }

        private Issue AddIssue(int newspaperId, int seasonNumber, int issueNumber, int issueFileId = 0)
        {
            var issue = new Issue
            {
                NewspaperId = newspaperId,
                SeasonNumber = seasonNumber,
                IssueNumber = issueNumber,
                Title = $"s{seasonNumber}e{issueNumber}",
                IssueFileId = issueFileId,
                Monitored = true,
                AirDateUtc = DateTime.UtcNow.AddDays(-1)
            };

            issue.Id = Db.Insert(issue).Id;

            return issue;
        }

        private IssueFile InsertIssueFile(Quality quality)
        {
            return Mocker.Resolve<MediaFileRepository>().Insert(new IssueFile
            {
                RelativePath = $"file-{quality.Id}",
                Quality = new QualityModel(quality),
                Languages = new List<Language> { Language.English }
            });
        }

        private void InsertHistory(int newspaperId, int issueId, Quality quality)
        {
            Mocker.Resolve<IHistoryRepository>().Insert(new IssueHistory
            {
                NewspaperId = newspaperId,
                IssueId = issueId,
                SourceTitle = "test",
                Date = DateTime.UtcNow,
                Quality = new QualityModel(quality),
                EventType = IssueHistoryEventType.Grabbed,
                Languages = new List<Language> { Language.English }
            });
        }

        private void InsertBlocklist(int newspaperId, Quality quality)
        {
            Mocker.Resolve<BlocklistRepository>().Insert(new Blocklist
            {
                NewspaperId = newspaperId,
                IssueIds = new List<int>(),
                SourceTitle = "test",
                Quality = new QualityModel(quality),
                Date = DateTime.UtcNow,
                Languages = new List<Language> { Language.English }
            });
        }
    }
}
