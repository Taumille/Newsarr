using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    public class ReleaseSearchServiceFixture : CoreTest<ReleaseSearchService>
    {
        private Mock<IIndexer> _mockIndexer;
        private Newspaper _xemNewspaper;
        private List<Issue> _xemIssues;

        [SetUp]
        public void SetUp()
        {
            _mockIndexer = Mocker.GetMock<IIndexer>();
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition { Id = 1 });
            _mockIndexer.SetupGet(s => s.SupportsSearch).Returns(true);

            Mocker.GetMock<IIndexerFactory>()
                  .Setup(s => s.AutomaticSearchEnabled(true))
                  .Returns(new List<IIndexer> { _mockIndexer.Object });

            Mocker.GetMock<IMakeDownloadDecision>()
                .Setup(s => s.GetSearchDecision(It.IsAny<List<Parser.Model.ReleaseInfo>>(), It.IsAny<SearchCriteriaBase>()))
                .Returns(new List<DownloadDecision>());

            _xemNewspaper = Builder<Newspaper>.CreateNew()
                .With(v => v.UseSceneNumbering = true)
                .With(v => v.Monitored = true)
                .Build();

            _xemIssues = new List<Issue>();

            Mocker.GetMock<INewspaperService>()
                .Setup(v => v.GetNewspaper(_xemNewspaper.Id))
                .Returns(_xemNewspaper);

            Mocker.GetMock<IIssueService>()
                .Setup(v => v.GetIssuesBySeason(_xemNewspaper.Id, It.IsAny<int>()))
                .Returns<int, int>((i, j) => _xemIssues.Where(d => d.SeasonNumber == j).ToList());

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                  .Returns(new List<SceneMapping>());

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneNames(It.IsAny<int>(), It.IsAny<List<int>>(), It.IsAny<List<int>>()))
                  .Returns(new List<string>());
        }

        private void WithIssue(int seasonNumber, int issueNumber, int? sceneSeasonNumber, int? sceneIssueNumber, string airDate = null)
        {
            var issue = Builder<Issue>.CreateNew()
                .With(v => v.NewspaperId == _xemNewspaper.Id)
                .With(v => v.Newspaper == _xemNewspaper)
                .With(v => v.SeasonNumber, seasonNumber)
                .With(v => v.IssueNumber, issueNumber)
                .With(v => v.SceneSeasonNumber, sceneSeasonNumber)
                .With(v => v.SceneIssueNumber, sceneIssueNumber)
                .With(v => v.AirDate = airDate ?? $"{2000 + seasonNumber}-{(issueNumber % 12) + 1:00}-05")
                .With(v => v.AirDateUtc = DateTime.ParseExact(v.AirDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal).ToUniversalTime())
                .With(v => v.Monitored = true)
                .Build();

            _xemIssues.Add(issue);
        }

        private void WithIssues()
        {
            // Season 1 maps to Scene Season 2 (one-to-one)
            WithIssue(1, 12, 2, 3);
            WithIssue(1, 13, 2, 4);

            // Season 2 maps to Scene Season 3 & 4 (one-to-one)
            WithIssue(2, 1, 3, 11);
            WithIssue(2, 2, 3, 12);
            WithIssue(2, 3, 4, 11);
            WithIssue(2, 4, 4, 12);

            // Season 3 maps to Scene Season 5 (partial)
            // Season 4 maps to Scene Season 5 & 6 (partial)
            WithIssue(3, 1, 5, 11);
            WithIssue(3, 2, 5, 12);
            WithIssue(4, 1, 5, 13);
            WithIssue(4, 2, 5, 14);
            WithIssue(4, 3, 6, 11);
            WithIssue(5, 1, 6, 12);

            // Season 7+ maps normally, so no mapping specified.
            WithIssue(7, 1, null, null);
            WithIssue(7, 2, null, null);
        }

        private List<SearchCriteriaBase> WatchForSearchCriteria()
        {
            var result = new List<SearchCriteriaBase>();

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SingleIssueSearchCriteria>()))
                .Callback<SingleIssueSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SeasonSearchCriteria>()))
                .Callback<SeasonSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<DailyIssueSearchCriteria>()))
                .Callback<DailyIssueSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<DailySeasonSearchCriteria>()))
                .Callback<DailySeasonSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<AnimeIssueSearchCriteria>()))
                .Callback<AnimeIssueSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<AnimeSeasonSearchCriteria>()))
                .Callback<AnimeSeasonSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SpecialIssueSearchCriteria>()))
                .Callback<SpecialIssueSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            return result;
        }

        [Test]
        public async Task Tags_IndexerTags_NewspaperNoTags_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 3 }
            });

            WithIssues();

            var allCriteria = WatchForSearchCriteria();

            await Subject.IssueSearch(_xemIssues.First(), true, false);

            var criteria = allCriteria.OfType<SingleIssueSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task Tags_IndexerNoTags_NewspaperTags_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1
            });

            _xemNewspaper = Builder<Newspaper>.CreateNew()
                .With(v => v.UseSceneNumbering = true)
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3 })
                .Build();

            Mocker.GetMock<INewspaperService>()
                .Setup(v => v.GetNewspaper(_xemNewspaper.Id))
                .Returns(_xemNewspaper);

            WithIssues();

            var allCriteria = WatchForSearchCriteria();

            await Subject.IssueSearch(_xemIssues.First(), true, false);

            var criteria = allCriteria.OfType<SingleIssueSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndNewspaperTagsMatch_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _xemNewspaper = Builder<Newspaper>.CreateNew()
                .With(v => v.UseSceneNumbering = true)
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3, 4, 5 })
                .Build();

            Mocker.GetMock<INewspaperService>()
                .Setup(v => v.GetNewspaper(_xemNewspaper.Id))
                .Returns(_xemNewspaper);

            WithIssues();

            var allCriteria = WatchForSearchCriteria();

            await Subject.IssueSearch(_xemIssues.First(), true, false);

            var criteria = allCriteria.OfType<SingleIssueSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndNewspaperTagsMismatch_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _xemNewspaper = Builder<Newspaper>.CreateNew()
                .With(v => v.UseSceneNumbering = true)
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 4, 5, 6 })
                .Build();

            Mocker.GetMock<INewspaperService>()
                .Setup(v => v.GetNewspaper(_xemNewspaper.Id))
                .Returns(_xemNewspaper);

            WithIssues();

            var allCriteria = WatchForSearchCriteria();

            await Subject.IssueSearch(_xemIssues.First(), true, false);

            var criteria = allCriteria.OfType<SingleIssueSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task scene_issuesearch()
        {
            WithIssues();

            var allCriteria = WatchForSearchCriteria();

            await Subject.IssueSearch(_xemIssues.First(), true, false);

            var criteria = allCriteria.OfType<SingleIssueSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].SeasonNumber.Should().Be(2);
            criteria[0].IssueNumber.Should().Be(3);
        }

        [Test]
        public async Task scene_seasonsearch()
        {
            WithIssues();

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, false, false, true, false);

            var criteria = allCriteria.OfType<SeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].SeasonNumber.Should().Be(2);
        }

        [Test]
        public async Task scene_seasonsearch_should_search_multiple_seasons()
        {
            WithIssues();

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 2, false, false, true, false);

            var criteria = allCriteria.OfType<SeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(2);
            criteria[0].SeasonNumber.Should().Be(3);
            criteria[1].SeasonNumber.Should().Be(4);
        }

        [Test]
        public async Task scene_seasonsearch_should_search_single_issue_if_possible()
        {
            WithIssues();

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 4, false, false, true, false);

            var criteria1 = allCriteria.OfType<SeasonSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<SingleIssueSearchCriteria>().ToList();

            criteria1.Count.Should().Be(1);
            criteria1[0].SeasonNumber.Should().Be(5);

            criteria2.Count.Should().Be(1);
            criteria2[0].SeasonNumber.Should().Be(6);
            criteria2[0].IssueNumber.Should().Be(11);
        }

        [Test]
        public async Task scene_seasonsearch_should_use_seasonnumber_if_no_scene_number_is_available()
        {
            WithIssues();

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 7, false, false, true, false);

            var criteria = allCriteria.OfType<SeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].SeasonNumber.Should().Be(7);
        }

        [Test]
        public async Task scene_seasonsearch_should_skip_search_if_no_issues_after_filtering()
        {
            WithIssues();
            _xemIssues.ForEach(e => e.IssueFileId = 1);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<SeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_completed_season_should_search_packs_only()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, false, false, true, false);

            allCriteria.OfType<AnimeSeasonSearchCriteria>().Should().NotBeEmpty();
            allCriteria.OfType<AnimeIssueSearchCriteria>().Should().BeEmpty();
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_issues_when_final_issue_airs_within_24_hours()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var season1 = _xemIssues.Where(e => e.SeasonNumber == 1).OrderBy(e => e.IssueNumber).ToList();
            season1[season1.Count - 1].AirDateUtc = DateTime.UtcNow.AddHours(6);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, false, false, true, false);

            allCriteria.OfType<AnimeSeasonSearchCriteria>().Should().NotBeEmpty();
            allCriteria.OfType<AnimeIssueSearchCriteria>().Should().BeEmpty();
        }

        [Test]
        public async Task season_search_for_anime_should_use_full_season_to_judge_completed_when_searching_a_subset()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var season1 = _xemIssues.Where(e => e.SeasonNumber == 1).OrderBy(e => e.IssueNumber).ToList();
            season1[season1.Count - 1].AirDateUtc = DateTime.UtcNow.AddDays(5);
            var subset = season1.Where(e => e.AirDateUtc.Value.Before(DateTime.UtcNow)).ToList();

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, subset, false, true, false);

            allCriteria.OfType<AnimeIssueSearchCriteria>().Should().NotBeEmpty();
        }

        [Test]
        public async Task season_search_for_anime_airing_season_should_search_aired_issues()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var season1 = _xemIssues.Where(e => e.SeasonNumber == 1).OrderBy(e => e.IssueNumber).ToList();
            season1[0].AirDateUtc = DateTime.UtcNow.AddDays(-1);
            season1[1].AirDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, false, false, true, false);

            var issueCriteria = allCriteria.OfType<AnimeIssueSearchCriteria>().ToList();
            issueCriteria.Should().HaveCount(1);
            issueCriteria.ForEach(c => c.IsSeasonSearch.Should().BeTrue());
        }

        [Test]
        public async Task season_search_for_anime_airing_should_search_for_each_monitored_aired_issue()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var season1 = _xemIssues.Where(e => e.SeasonNumber == 1).OrderBy(e => e.IssueNumber).ToList();
            season1[0].AirDateUtc = DateTime.UtcNow.AddDays(-1);
            season1[season1.Count - 1].AirDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeIssueSearchCriteria>().ToList();

            criteria.Count.Should().Be(season1.Count(e => e.AirDateUtc.Value.Before(DateTime.UtcNow)));
        }

        [Test]
        public async Task season_search_for_anime_airing_should_not_search_for_unmonitored_issues()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.Monitored = false);
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var season1 = _xemIssues.Where(e => e.SeasonNumber == 1).OrderBy(e => e.IssueNumber).ToList();
            season1[0].AirDateUtc = DateTime.UtcNow.AddDays(-1);
            season1[season1.Count - 1].AirDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, false, true, true, false);

            var criteria = allCriteria.OfType<AnimeIssueSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_for_unaired_issues()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.AirDateUtc = DateTime.UtcNow.AddDays(5));
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, seasonNumber, false, false, true, false);

            var criteria = allCriteria.OfType<AnimeIssueSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_for_issues_with_files()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 1);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, seasonNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeIssueSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_airing_should_set_isSeasonSearch_flag()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var season1 = _xemIssues.Where(e => e.SeasonNumber == 1).OrderBy(e => e.IssueNumber).ToList();
            season1[0].AirDateUtc = DateTime.UtcNow.AddDays(-1);
            season1[season1.Count - 1].AirDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeIssueSearchCriteria>().ToList();

            criteria.Should().NotBeEmpty();
            criteria.ForEach(c => c.IsSeasonSearch.Should().BeTrue());
        }

        [Test]
        public async Task season_search_for_anime_should_search_for_each_monitored_season()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, seasonNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeSeasonSearchCriteria>().ToList();

            var issuesForSeason1 = _xemIssues.Where(e => e.SeasonNumber == seasonNumber);
            criteria.Count.Should().Be(issuesForSeason1.Select(e => e.SeasonNumber).Distinct().Count());
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_for_unmonitored_season()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.Monitored = false);
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, seasonNumber, false, true, true, false);

            var criteria = allCriteria.OfType<AnimeSeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_for_unaired_season()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.AirDateUtc = DateTime.UtcNow.AddDays(5));
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, seasonNumber, false, false, true, false);

            var criteria = allCriteria.OfType<AnimeSeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_should_not_search_for_season_with_files()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 1);

            var seasonNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, seasonNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeSeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task season_search_for_anime_should_pass_search_mode_from_scene_mapping()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            // Season 1 issues map to scene season 2 (see WithIssues), so the scene
            // mapping must target scene season 2 to survive the season filter.
            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                  .Returns(new List<SceneMapping>
                  {
                      new SceneMapping
                      {
                          TvdbId = _xemNewspaper.TvdbId,
                          SearchTerm = "Newsarrs Season Title",
                          ParseTerm = "newsarrsseasontitle",
                          SeasonNumber = 2,
                          SceneSeasonNumber = 2,
                          SearchMode = SearchMode.SearchTitle
                      }
                  });

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeSeasonSearchCriteria>().ToList();

            criteria.Should().Contain(c => c.SearchMode == SearchMode.SearchTitle);
            criteria.Should().Contain(c => c.SceneTitles.Contains("Newsarrs Season Title"));
        }

        [Test]
        public async Task season_search_for_anime_should_search_a_newspaper_wide_alias_and_a_season_title_together()
        {
            WithIssues();
            _xemNewspaper.NewspaperType = NewspaperTypes.Anime;
            _xemIssues.ForEach(e => e.IssueFileId = 0);

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                  .Returns(new List<SceneMapping>
                  {
                      new SceneMapping
                      {
                          TvdbId = _xemNewspaper.TvdbId,
                          SearchTerm = "Newsarrs Season Title",
                          ParseTerm = "newsarrsseasontitle",
                          SeasonNumber = 2,
                          SceneSeasonNumber = 2
                      },
                      new SceneMapping
                      {
                          TvdbId = _xemNewspaper.TvdbId,
                          SearchTerm = "Newsarrs Newspaper Alias",
                          ParseTerm = "newsarrsnewspaperalias",
                          SearchMode = SearchMode.SearchTitle
                      }
                  });

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeSeasonSearchCriteria>().ToList();

            criteria.Should().ContainSingle();
            criteria.First().SceneTitles.Should().Contain("Newsarrs Season Title");
            criteria.First().SceneTitles.Should().Contain("Newsarrs Newspaper Alias");
            criteria.First().SeasonSceneTitles.Should().BeEquivalentTo(new[] { "Newsarrs Season Title" });
        }

        [Test]
        public async Task season_search_for_daily_should_search_multiple_years()
        {
            WithIssue(1, 1, null, null, "2005-12-30");
            WithIssue(1, 2, null, null, "2005-12-31");
            WithIssue(1, 3, null, null, "2006-01-01");
            WithIssue(1, 4, null, null, "2006-01-02");
            _xemNewspaper.NewspaperType = NewspaperTypes.Daily;

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, false, false, true, false);

            var criteria = allCriteria.OfType<DailySeasonSearchCriteria>().ToList();

            criteria.Count.Should().Be(2);
            criteria[0].Year.Should().Be(2005);
            criteria[1].Year.Should().Be(2006);
        }

        [Test]
        public async Task season_search_for_daily_should_search_single_issue_if_possible()
        {
            WithIssue(1, 1, null, null, "2005-12-30");
            WithIssue(1, 2, null, null, "2005-12-31");
            WithIssue(1, 3, null, null, "2006-01-01");
            _xemNewspaper.NewspaperType = NewspaperTypes.Daily;

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, false, false, true, false);

            var criteria1 = allCriteria.OfType<DailySeasonSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<DailyIssueSearchCriteria>().ToList();

            criteria1.Count.Should().Be(1);
            criteria1[0].Year.Should().Be(2005);

            criteria2.Count.Should().Be(1);
            criteria2[0].AirDate.Should().Be(new DateTime(2006, 1, 1));
        }

        [Test]
        public async Task season_search_for_daily_should_not_search_for_unmonitored_issues()
        {
            WithIssue(1, 1, null, null, "2005-12-30");
            WithIssue(1, 2, null, null, "2005-12-31");
            WithIssue(1, 3, null, null, "2006-01-01");
            _xemNewspaper.NewspaperType = NewspaperTypes.Daily;
            _xemIssues[0].Monitored = false;

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 1, false, true, true, false);

            var criteria1 = allCriteria.OfType<DailySeasonSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<DailyIssueSearchCriteria>().ToList();

            criteria1.Should().HaveCount(0);
            criteria2.Should().HaveCount(2);
        }

        [Test]
        public async Task getscenenames_should_use_seasonnumber_if_no_scene_seasonnumber_is_available()
        {
            WithIssues();

            var allCriteria = WatchForSearchCriteria();

            await Subject.SeasonSearch(_xemNewspaper.Id, 7, false, false, true, false);

            Mocker.GetMock<ISceneMappingService>()
                  .Verify(v => v.FindByTvdbId(_xemNewspaper.Id), Times.Once());

            allCriteria.Should().HaveCount(1);
            allCriteria.First().Should().BeOfType<SeasonSearchCriteria>();
            allCriteria.First().As<SeasonSearchCriteria>().SeasonNumber.Should().Be(7);
        }

        [Test]
        public async Task issue_search_should_use_all_available_numbering_from_services_and_xem()
        {
            WithIssue(1, 12, 2, 3);

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                .Returns(new List<SceneMapping>
                {
                    new SceneMapping
                    {
                        TvdbId = _xemNewspaper.TvdbId,
                        SearchTerm = _xemNewspaper.Title,
                        ParseTerm = _xemNewspaper.Title,
                        FilterRegex = "(?i)-(BTN)$",
                        SeasonNumber = 1,
                        SceneSeasonNumber = 1,
                        SceneOrigin = "tvdb",
                        Type = "ServicesProvider"
                    }
                });

            var allCriteria = WatchForSearchCriteria();

            await Subject.IssueSearch(_xemIssues.First(), false, false);

            Mocker.GetMock<ISceneMappingService>()
                .Verify(v => v.FindByTvdbId(_xemNewspaper.Id), Times.Once());

            allCriteria.Should().HaveCount(2);

            allCriteria.First().Should().BeOfType<SingleIssueSearchCriteria>();
            allCriteria.First().As<SingleIssueSearchCriteria>().SeasonNumber.Should().Be(1);
            allCriteria.First().As<SingleIssueSearchCriteria>().IssueNumber.Should().Be(12);

            allCriteria.Last().Should().BeOfType<SingleIssueSearchCriteria>();
            allCriteria.Last().As<SingleIssueSearchCriteria>().SeasonNumber.Should().Be(2);
            allCriteria.Last().As<SingleIssueSearchCriteria>().IssueNumber.Should().Be(3);
        }

        [Test]
        public async Task issue_search_should_include_newspaper_title_when_not_a_direct_title_match()
        {
            _xemNewspaper.Title = "Newsarr's Title";
            _xemNewspaper.CleanTitle = "newsarrstitle";

            WithIssue(1, 12, 2, 3);

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                .Returns(new List<SceneMapping>
                {
                    new SceneMapping
                    {
                        TvdbId = _xemNewspaper.TvdbId,
                        SearchTerm = "Newsarrs Title",
                        ParseTerm = _xemNewspaper.CleanTitle,
                        SeasonNumber = 1,
                        SceneSeasonNumber = 1,
                        SceneOrigin = "tvdb",
                        Type = "ServicesProvider"
                    }
                });

            var allCriteria = WatchForSearchCriteria();

            await Subject.IssueSearch(_xemIssues.First(), false, false);

            Mocker.GetMock<ISceneMappingService>()
                .Verify(v => v.FindByTvdbId(_xemNewspaper.Id), Times.Once());

            allCriteria.Should().HaveCount(2);

            allCriteria.First().Should().BeOfType<SingleIssueSearchCriteria>();
            allCriteria.First().As<SingleIssueSearchCriteria>().SeasonNumber.Should().Be(1);
            allCriteria.First().As<SingleIssueSearchCriteria>().IssueNumber.Should().Be(12);

            allCriteria.Last().Should().BeOfType<SingleIssueSearchCriteria>();
            allCriteria.Last().As<SingleIssueSearchCriteria>().SeasonNumber.Should().Be(2);
            allCriteria.Last().As<SingleIssueSearchCriteria>().IssueNumber.Should().Be(3);
        }
    }
}
