using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Statistics;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.StatisticsTests;

[TestFixture]
public class StatisticsRepositoryFixture : DbTest<StatisticsRepository, Newspaper>
{
    private int _nextTvdbId = 1;
    private int _nextIssueNumber = 1;
    private int _nextIssueFileNumber = 1;
    private int _nextQualityProfileNumber = 1;

    private Newspaper GivenNewspaper(bool monitored = true,
                               NewspaperStatusType status = NewspaperStatusType.Continuing,
                               NewspaperTypes newspaperType = NewspaperTypes.Standard,
                               int qualityProfileId = 1,
                               string path = null,
                               HashSet<int> tags = null)
    {
        var tvdbId = _nextTvdbId++;

        var newspaper = Builder<Newspaper>.CreateNew()
                                    .With(s => s.TvdbId = tvdbId)
                                    .With(s => s.TitleSlug = $"title-slug-{tvdbId}")
                                    .With(s => s.Monitored = monitored)
                                    .With(s => s.Status = status)
                                    .With(s => s.NewspaperType = newspaperType)
                                    .With(s => s.QualityProfileId = qualityProfileId)
                                    .With(s => s.Path = (path ?? $"/tv/Title {tvdbId}").AsOsAgnostic())
                                    .With(s => s.Tags = tags ?? new HashSet<int>())
                                    .BuildNew();

        newspaper.Id = Db.Insert(newspaper).Id;

        return newspaper;
    }

    private void GivenIssue(int newspaperId, bool monitored = true, DateTime? airDateUtc = null, int issueFileId = 0, int seasonNumber = 1)
    {
        var issue = Builder<Issue>.CreateNew()
                                      .With(e => e.NewspaperId = newspaperId)
                                      .With(e => e.SeasonNumber = seasonNumber)
                                      .With(e => e.IssueNumber = _nextIssueNumber++)
                                      .With(e => e.Monitored = monitored)
                                      .With(e => e.AirDateUtc = airDateUtc)
                                      .With(e => e.IssueFileId = issueFileId)
                                      .BuildNew();

        Db.Insert(issue);
    }

    private void GivenIssueFile(int newspaperId, long size, Quality quality = null)
    {
        var issueFile = Builder<IssueFile>.CreateNew()
                                              .With(f => f.NewspaperId = newspaperId)
                                              .With(f => f.RelativePath = $"Season 1\\Issue {_nextIssueFileNumber++}.mkv")
                                              .With(f => f.Size = size)
                                              .With(f => f.Quality = new QualityModel(quality ?? Quality.HDTV720p))
                                              .With(f => f.Languages = new List<Language> { Language.English })
                                              .BuildNew();

        Db.Insert(issueFile);
    }

    private Tag GivenTag(string label)
    {
        var tag = new Tag { Label = label };

        tag.Id = Db.Insert(tag).Id;

        return tag;
    }

    private QualityProfile GivenQualityProfile()
    {
        var profile = Builder<QualityProfile>.CreateNew()
                                             .With(p => p.Name = $"Profile {_nextQualityProfileNumber++}")
                                             .With(p => p.Items = Qualities.QualityFixture.GetDefaultQualities())
                                             .With(p => p.FormatItems = new List<ProfileFormatItem>())
                                             .BuildNew();

        profile.Id = Db.Insert(profile).Id;

        return profile;
    }

    [Test]
    public void should_return_zeros_when_library_is_empty()
    {
        var stats = Subject.GetLibraryStatistics();

        stats.NewspaperCount.Should().Be(0);
        stats.MonitoredNewspaperCount.Should().Be(0);
        stats.CompletedNewspaperCount.Should().Be(0);
        stats.SeasonCount.Should().Be(0);
        stats.CompletedSeasonCount.Should().Be(0);
        stats.ContinuingNewspaperCount.Should().Be(0);
        stats.EndedNewspaperCount.Should().Be(0);
        stats.UpcomingNewspaperCount.Should().Be(0);
        stats.DeletedNewspaperCount.Should().Be(0);
        stats.StandardNewspaperCount.Should().Be(0);
        stats.DailyNewspaperCount.Should().Be(0);
        stats.AnimeNewspaperCount.Should().Be(0);
        stats.TotalIssueCount.Should().Be(0);
        stats.MonitoredIssueCount.Should().Be(0);
        stats.DownloadedIssueCount.Should().Be(0);
        stats.MissingIssueCount.Should().Be(0);
        stats.UnairedIssueCount.Should().Be(0);
        stats.IssueFileCount.Should().Be(0);
        stats.SizeOnDisk.Should().Be(0);
        stats.QualityProfileStatistics.Should().BeEmpty();
        stats.QualityStatistics.Should().BeEmpty();
        stats.TagStatistics.Should().BeEmpty();
    }

    [Test]
    public void should_count_newspaper_by_monitored_and_status()
    {
        GivenNewspaper(monitored: true, status: NewspaperStatusType.Continuing);
        GivenNewspaper(monitored: false, status: NewspaperStatusType.Ended);
        GivenNewspaper(monitored: true, status: NewspaperStatusType.Upcoming);
        GivenNewspaper(monitored: false, status: NewspaperStatusType.Deleted);

        var stats = Subject.GetLibraryStatistics();

        stats.NewspaperCount.Should().Be(4);
        stats.MonitoredNewspaperCount.Should().Be(2);
        stats.ContinuingNewspaperCount.Should().Be(1);
        stats.EndedNewspaperCount.Should().Be(1);
        stats.UpcomingNewspaperCount.Should().Be(1);
        stats.DeletedNewspaperCount.Should().Be(1);
    }

    [Test]
    public void should_count_newspaper_by_type()
    {
        GivenNewspaper(newspaperType: NewspaperTypes.Standard);
        GivenNewspaper(newspaperType: NewspaperTypes.Standard);
        GivenNewspaper(newspaperType: NewspaperTypes.Daily);
        GivenNewspaper(newspaperType: NewspaperTypes.Anime);

        var stats = Subject.GetLibraryStatistics();

        stats.StandardNewspaperCount.Should().Be(2);
        stats.DailyNewspaperCount.Should().Be(1);
        stats.AnimeNewspaperCount.Should().Be(1);
    }

    [Test]
    public void should_count_completed_newspaper()
    {
        var aired = DateTime.UtcNow.AddDays(-5);
        var unaired = DateTime.UtcNow.AddDays(5);

        var completeNewspaper = GivenNewspaper();
        var incompleteNewspaper = GivenNewspaper();
        GivenNewspaper();

        GivenIssue(completeNewspaper.Id, monitored: true, airDateUtc: aired, issueFileId: 1);
        GivenIssue(completeNewspaper.Id, monitored: true, airDateUtc: unaired);
        GivenIssue(incompleteNewspaper.Id, monitored: true, airDateUtc: aired);

        var stats = Subject.GetLibraryStatistics();

        stats.NewspaperCount.Should().Be(3);
        stats.CompletedNewspaperCount.Should().Be(1);
    }

    [Test]
    public void should_count_seasons_excluding_specials()
    {
        var newspaper = GivenNewspaper();
        var aired = DateTime.UtcNow.AddDays(-5);

        GivenIssue(newspaper.Id, monitored: true, airDateUtc: aired, issueFileId: 1, seasonNumber: 0);
        GivenIssue(newspaper.Id, monitored: true, airDateUtc: aired, issueFileId: 1, seasonNumber: 1);
        GivenIssue(newspaper.Id, monitored: true, airDateUtc: aired, seasonNumber: 2);

        var stats = Subject.GetLibraryStatistics();

        stats.SeasonCount.Should().Be(2);
        stats.CompletedSeasonCount.Should().Be(1);
    }

    [Test]
    public void should_count_issues()
    {
        var newspaper = GivenNewspaper();
        var aired = DateTime.UtcNow.AddDays(-5);
        var unaired = DateTime.UtcNow.AddDays(5);

        GivenIssue(newspaper.Id, monitored: true, airDateUtc: aired);
        GivenIssue(newspaper.Id, monitored: true, airDateUtc: aired, issueFileId: 1);
        GivenIssue(newspaper.Id, monitored: false, airDateUtc: aired);
        GivenIssue(newspaper.Id, monitored: true, airDateUtc: unaired);
        GivenIssue(newspaper.Id, monitored: true, airDateUtc: null);

        var stats = Subject.GetLibraryStatistics();

        stats.TotalIssueCount.Should().Be(5);
        stats.MonitoredIssueCount.Should().Be(4);
        stats.DownloadedIssueCount.Should().Be(1);
        stats.MissingIssueCount.Should().Be(1);
        stats.UnairedIssueCount.Should().Be(2);
    }

    [Test]
    public void should_not_count_unaired_issue_with_file_as_unaired()
    {
        var newspaper = GivenNewspaper();

        GivenIssue(newspaper.Id, monitored: true, airDateUtc: DateTime.UtcNow.AddDays(5), issueFileId: 1);

        var stats = Subject.GetLibraryStatistics();

        stats.DownloadedIssueCount.Should().Be(1);
        stats.UnairedIssueCount.Should().Be(0);
    }

    [Test]
    public void should_not_count_missing_issue_when_newspaper_is_unmonitored()
    {
        var newspaper = GivenNewspaper(monitored: false);

        GivenIssue(newspaper.Id, monitored: true, airDateUtc: DateTime.UtcNow.AddDays(-5));

        var stats = Subject.GetLibraryStatistics();

        stats.TotalIssueCount.Should().Be(1);
        stats.MissingIssueCount.Should().Be(0);
    }

    [Test]
    public void should_not_count_missing_issue_when_issue_has_file()
    {
        var newspaper = GivenNewspaper();

        GivenIssue(newspaper.Id, monitored: true, airDateUtc: DateTime.UtcNow.AddDays(-5), issueFileId: 1);

        var stats = Subject.GetLibraryStatistics();

        stats.MissingIssueCount.Should().Be(0);
    }

    [Test]
    public void should_sum_issue_file_count_and_size_on_disk()
    {
        var newspaper = GivenNewspaper();

        GivenIssueFile(newspaper.Id, 100);
        GivenIssueFile(newspaper.Id, 200);

        var stats = Subject.GetLibraryStatistics();

        stats.IssueFileCount.Should().Be(2);
        stats.SizeOnDisk.Should().Be(300);
    }

    [Test]
    public void should_count_newspaper_and_files_per_quality_profile()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        var newspaper1 = GivenNewspaper(qualityProfileId: profile1.Id);
        GivenNewspaper(qualityProfileId: profile1.Id);

        GivenIssueFile(newspaper1.Id, 100);
        GivenIssueFile(newspaper1.Id, 200);

        var stats = Subject.GetLibraryStatistics();

        stats.QualityProfileStatistics.Should().HaveCount(2);

        var profile1Stats = stats.QualityProfileStatistics[0];
        profile1Stats.QualityProfileId.Should().Be(profile1.Id);
        profile1Stats.Name.Should().Be(profile1.Name);
        profile1Stats.NewspaperCount.Should().Be(2);
        profile1Stats.IssueFileCount.Should().Be(2);
        profile1Stats.SizeOnDisk.Should().Be(300);

        var profile2Stats = stats.QualityProfileStatistics[1];
        profile2Stats.QualityProfileId.Should().Be(profile2.Id);
        profile2Stats.Name.Should().Be(profile2.Name);
        profile2Stats.NewspaperCount.Should().Be(0);
        profile2Stats.IssueFileCount.Should().Be(0);
        profile2Stats.SizeOnDisk.Should().Be(0);
    }

    [Test]
    public void should_filter_newspaper_counts_by_root_folder()
    {
        GivenNewspaper(path: "/tv/Show 1".AsOsAgnostic());
        GivenNewspaper(path: "/tv2/Show 2".AsOsAgnostic());
        GivenNewspaper(path: "/films/Show 3".AsOsAgnostic());

        Subject.GetLibraryStatistics().NewspaperCount.Should().Be(3);
        Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } }).NewspaperCount.Should().Be(1);
        Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv/".AsOsAgnostic() } }).NewspaperCount.Should().Be(1);
        Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/music".AsOsAgnostic() } }).NewspaperCount.Should().Be(0);
    }

    [Test]
    public void should_filter_issue_and_file_counts_by_root_folder()
    {
        var newspaper1 = GivenNewspaper(path: "/tv/Show 1".AsOsAgnostic());
        var newspaper2 = GivenNewspaper(path: "/tv2/Show 2".AsOsAgnostic());

        GivenIssue(newspaper1.Id, monitored: true, airDateUtc: DateTime.UtcNow.AddDays(-5));
        GivenIssue(newspaper2.Id, monitored: true, airDateUtc: DateTime.UtcNow.AddDays(-5));

        GivenIssueFile(newspaper1.Id, 100, Quality.HDTV720p);
        GivenIssueFile(newspaper2.Id, 200, Quality.Bluray1080p);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } });

        stats.TotalIssueCount.Should().Be(1);
        stats.MissingIssueCount.Should().Be(1);
        stats.SeasonCount.Should().Be(1);
        stats.CompletedNewspaperCount.Should().Be(0);
        stats.CompletedSeasonCount.Should().Be(0);
        stats.IssueFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);
        stats.QualityStatistics.Should().HaveCount(1);
        stats.QualityStatistics[0].Quality.Should().Be(Quality.HDTV720p);
    }

    [Test]
    public void should_keep_all_quality_profiles_when_filtering_by_root_folder()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        var newspaper1 = GivenNewspaper(qualityProfileId: profile1.Id, path: "/tv/Show 1".AsOsAgnostic());
        var newspaper2 = GivenNewspaper(qualityProfileId: profile2.Id, path: "/tv2/Show 2".AsOsAgnostic());

        GivenIssueFile(newspaper1.Id, 100);
        GivenIssueFile(newspaper2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } });

        stats.QualityProfileStatistics.Should().HaveCount(2);

        var profile1Stats = stats.QualityProfileStatistics[0];
        profile1Stats.NewspaperCount.Should().Be(1);
        profile1Stats.IssueFileCount.Should().Be(1);
        profile1Stats.SizeOnDisk.Should().Be(100);

        var profile2Stats = stats.QualityProfileStatistics[1];
        profile2Stats.NewspaperCount.Should().Be(0);
        profile2Stats.IssueFileCount.Should().Be(0);
        profile2Stats.SizeOnDisk.Should().Be(0);
    }

    [Test]
    public void should_count_newspaper_and_files_per_tag()
    {
        var hdTag = GivenTag("hd");
        var animeTag = GivenTag("anime");
        GivenTag("unused");

        var newspaper1 = GivenNewspaper(tags: new HashSet<int> { hdTag.Id });
        var newspaper2 = GivenNewspaper(tags: new HashSet<int> { hdTag.Id, animeTag.Id });
        GivenNewspaper();

        GivenIssueFile(newspaper1.Id, 100);
        GivenIssueFile(newspaper2.Id, 200);

        var stats = Subject.GetLibraryStatistics();

        stats.TagStatistics.Should().HaveCount(3);

        var animeStats = stats.TagStatistics[0];
        animeStats.Label.Should().Be("anime");
        animeStats.NewspaperCount.Should().Be(1);
        animeStats.IssueFileCount.Should().Be(1);
        animeStats.SizeOnDisk.Should().Be(200);

        var hdStats = stats.TagStatistics[1];
        hdStats.Label.Should().Be("hd");
        hdStats.NewspaperCount.Should().Be(2);
        hdStats.IssueFileCount.Should().Be(2);
        hdStats.SizeOnDisk.Should().Be(300);

        var unusedStats = stats.TagStatistics[2];
        unusedStats.Label.Should().Be("unused");
        unusedStats.NewspaperCount.Should().Be(0);
        unusedStats.IssueFileCount.Should().Be(0);
        unusedStats.SizeOnDisk.Should().Be(0);
    }

    [Test]
    public void should_keep_all_tags_when_filtering_by_root_folder()
    {
        var tag = GivenTag("hd");

        var newspaper1 = GivenNewspaper(path: "/tv/Show 1".AsOsAgnostic(), tags: new HashSet<int> { tag.Id });
        var newspaper2 = GivenNewspaper(path: "/tv2/Show 2".AsOsAgnostic(), tags: new HashSet<int> { tag.Id });

        GivenIssueFile(newspaper1.Id, 100);
        GivenIssueFile(newspaper2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } });

        stats.TagStatistics.Should().HaveCount(1);
        stats.TagStatistics[0].NewspaperCount.Should().Be(1);
        stats.TagStatistics[0].IssueFileCount.Should().Be(1);
        stats.TagStatistics[0].SizeOnDisk.Should().Be(100);
    }

    [Test]
    public void should_filter_by_monitored()
    {
        var monitored = GivenNewspaper(monitored: true);
        var unmonitored = GivenNewspaper(monitored: false);

        GivenIssueFile(monitored.Id, 100);
        GivenIssueFile(unmonitored.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { Monitored = true });

        stats.NewspaperCount.Should().Be(1);
        stats.IssueFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);
    }

    [Test]
    public void should_filter_by_quality_profile()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        var newspaper1 = GivenNewspaper(qualityProfileId: profile1.Id);
        var newspaper2 = GivenNewspaper(qualityProfileId: profile2.Id);

        GivenIssueFile(newspaper1.Id, 100);
        GivenIssueFile(newspaper2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { QualityProfileIds = new List<int> { profile2.Id } });

        stats.NewspaperCount.Should().Be(1);
        stats.IssueFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(200);
    }

    [Test]
    public void should_filter_by_newspaper_type()
    {
        var anime = GivenNewspaper(newspaperType: NewspaperTypes.Anime);
        var standard = GivenNewspaper(newspaperType: NewspaperTypes.Standard);

        GivenIssueFile(anime.Id, 100);
        GivenIssueFile(standard.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { NewspaperTypes = new List<NewspaperTypes> { NewspaperTypes.Anime } });

        stats.NewspaperCount.Should().Be(1);
        stats.AnimeNewspaperCount.Should().Be(1);
        stats.StandardNewspaperCount.Should().Be(0);
        stats.IssueFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);
    }

    [Test]
    public void should_filter_by_tag()
    {
        var tag = GivenTag("4k");
        var otherTag = GivenTag("kids");

        var tagged = GivenNewspaper(tags: new HashSet<int> { tag.Id });
        var otherTagged = GivenNewspaper(tags: new HashSet<int> { otherTag.Id });
        GivenNewspaper();

        GivenIssueFile(tagged.Id, 100);
        GivenIssueFile(otherTagged.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { TagIds = new List<int> { tag.Id } });

        stats.NewspaperCount.Should().Be(1);
        stats.IssueFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);

        stats.TagStatistics.Should().HaveCount(2);
        stats.TagStatistics[0].Label.Should().Be("4k");
        stats.TagStatistics[0].NewspaperCount.Should().Be(1);
        stats.TagStatistics[1].Label.Should().Be("kids");
        stats.TagStatistics[1].NewspaperCount.Should().Be(0);
    }

    [Test]
    public void should_filter_by_multiple_root_folders()
    {
        var newspaper1 = GivenNewspaper(path: "/tv/Show 1".AsOsAgnostic());
        var newspaper2 = GivenNewspaper(path: "/films/Show 2".AsOsAgnostic());
        GivenNewspaper(path: "/tv2/Show 3".AsOsAgnostic());

        GivenIssueFile(newspaper1.Id, 100);
        GivenIssueFile(newspaper2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            RootFolderPaths = new List<string> { "/tv".AsOsAgnostic(), "/films".AsOsAgnostic() }
        });

        stats.NewspaperCount.Should().Be(2);
        stats.IssueFileCount.Should().Be(2);
        stats.SizeOnDisk.Should().Be(300);
    }

    [Test]
    public void should_filter_by_multiple_tags()
    {
        var tag1 = GivenTag("4k");
        var tag2 = GivenTag("kids");

        var newspaper1 = GivenNewspaper(tags: new HashSet<int> { tag1.Id });
        var newspaper2 = GivenNewspaper(tags: new HashSet<int> { tag2.Id });
        GivenNewspaper();

        GivenIssueFile(newspaper1.Id, 100);
        GivenIssueFile(newspaper2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            TagIds = new List<int> { tag1.Id, tag2.Id }
        });

        stats.NewspaperCount.Should().Be(2);
        stats.IssueFileCount.Should().Be(2);
        stats.SizeOnDisk.Should().Be(300);
    }

    [Test]
    public void should_filter_by_multiple_quality_profiles()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();
        var profile3 = GivenQualityProfile();

        GivenNewspaper(qualityProfileId: profile1.Id);
        GivenNewspaper(qualityProfileId: profile2.Id);
        GivenNewspaper(qualityProfileId: profile3.Id);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            QualityProfileIds = new List<int> { profile1.Id, profile3.Id }
        });

        stats.NewspaperCount.Should().Be(2);
    }

    [Test]
    public void should_filter_by_multiple_newspaper_types()
    {
        GivenNewspaper(newspaperType: NewspaperTypes.Standard);
        GivenNewspaper(newspaperType: NewspaperTypes.Daily);
        GivenNewspaper(newspaperType: NewspaperTypes.Anime);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            NewspaperTypes = new List<NewspaperTypes> { NewspaperTypes.Daily, NewspaperTypes.Anime }
        });

        stats.NewspaperCount.Should().Be(2);
        stats.DailyNewspaperCount.Should().Be(1);
        stats.AnimeNewspaperCount.Should().Be(1);
        stats.StandardNewspaperCount.Should().Be(0);
    }

    [Test]
    public void should_exclude_root_folders()
    {
        GivenNewspaper(path: "/tv/Show 1".AsOsAgnostic());
        GivenNewspaper(path: "/tv2/Show 2".AsOsAgnostic());
        GivenNewspaper(path: "/films/Show 3".AsOsAgnostic());

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() },
            RootFolderPathsNot = true
        });

        stats.NewspaperCount.Should().Be(2);
    }

    [Test]
    public void should_exclude_tags()
    {
        var tag1 = GivenTag("4k");
        var tag2 = GivenTag("kids");

        GivenNewspaper(tags: new HashSet<int> { tag1.Id });
        GivenNewspaper(tags: new HashSet<int> { tag2.Id });
        GivenNewspaper();

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            TagIds = new List<int> { tag1.Id, tag2.Id },
            TagIdsNot = true
        });

        stats.NewspaperCount.Should().Be(1);
    }

    [Test]
    public void should_exclude_quality_profiles()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        GivenNewspaper(qualityProfileId: profile1.Id);
        GivenNewspaper(qualityProfileId: profile2.Id);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            QualityProfileIds = new List<int> { profile1.Id },
            QualityProfileIdsNot = true
        });

        stats.NewspaperCount.Should().Be(1);
    }

    [Test]
    public void should_exclude_newspaper_types()
    {
        GivenNewspaper(newspaperType: NewspaperTypes.Standard);
        GivenNewspaper(newspaperType: NewspaperTypes.Daily);
        GivenNewspaper(newspaperType: NewspaperTypes.Anime);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            NewspaperTypes = new List<NewspaperTypes> { NewspaperTypes.Anime },
            NewspaperTypesNot = true
        });

        stats.NewspaperCount.Should().Be(2);
        stats.AnimeNewspaperCount.Should().Be(0);
    }

    [Test]
    public void should_combine_filters()
    {
        var tag = GivenTag("4k");

        var taggedMonitored = GivenNewspaper(monitored: true, tags: new HashSet<int> { tag.Id });
        var taggedUnmonitored = GivenNewspaper(monitored: false, tags: new HashSet<int> { tag.Id });
        GivenNewspaper(monitored: true);

        GivenIssueFile(taggedMonitored.Id, 100);
        GivenIssueFile(taggedUnmonitored.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { TagIds = new List<int> { tag.Id }, Monitored = true });

        stats.NewspaperCount.Should().Be(1);
        stats.IssueFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);
    }

    [Test]
    public void should_count_issue_files_per_quality()
    {
        var newspaper = GivenNewspaper();

        GivenIssueFile(newspaper.Id, 100, Quality.HDTV720p);
        GivenIssueFile(newspaper.Id, 200, Quality.HDTV720p);
        GivenIssueFile(newspaper.Id, 400, Quality.Bluray1080p);

        var stats = Subject.GetLibraryStatistics();

        stats.QualityStatistics.Should().HaveCount(2);

        var hdtvStats = stats.QualityStatistics[0];
        hdtvStats.Quality.Should().Be(Quality.HDTV720p);
        hdtvStats.IssueFileCount.Should().Be(2);
        hdtvStats.SizeOnDisk.Should().Be(300);

        var blurayStats = stats.QualityStatistics[1];
        blurayStats.Quality.Should().Be(Quality.Bluray1080p);
        blurayStats.IssueFileCount.Should().Be(1);
        blurayStats.SizeOnDisk.Should().Be(400);
    }
}
