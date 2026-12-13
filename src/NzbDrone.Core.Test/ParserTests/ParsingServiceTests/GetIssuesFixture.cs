using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetIssuesFixture : TestBase<ParsingService>
    {
        private Newspaper _newspaper;
        private List<Issue> _issues;
        private ParsedIssueInfo _parsedIssueInfo;
        private SingleIssueSearchCriteria _singleIssueSearchCriteria;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                .With(s => s.Title = "30 Stone")
                .With(s => s.CleanTitle = "stone")
                .With(s => s.SeasonType = SeasonType.Official)
                .Build();

            _issues = Builder<Issue>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.AirDate = DateTime.Today.ToString(Issue.AIR_DATE_FORMAT))
                                        .Build()
                                        .ToList();

            _parsedIssueInfo = new ParsedIssueInfo
            {
                NewspaperTitle = _newspaper.Title,
                SeasonNumbers = [1],
                IssueNumbers = [1],
                AbsoluteIssueNumbers = Array.Empty<int>(),
                Languages = [Language.English]
            };

            _singleIssueSearchCriteria = new SingleIssueSearchCriteria
            {
                Newspaper = _newspaper,
                IssueNumber = _issues.First().IssueNumber,
                SeasonNumber = _issues.First().SeasonNumber,
                Issues = _issues
            };

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Newspaper> { _newspaper });

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMappings(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(new Dictionary<int, SceneMapping>());

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(It.IsAny<int>()))
                  .Returns(new List<Issue>());
        }

        private void GivenDailyNewspaper()
        {
            _newspaper.NewspaperType = NewspaperTypes.Daily;
        }

        [TestCase(2)]
        [TestCase(7)]
        [TestCase(14)]
        public void should_match_early_daily_release_to_known_air_date(int days)
        {
            GivenDailyNewspaper();
            var airDate = DateTime.Today.AddDays(days).ToString(Issue.AIR_DATE_FORMAT);
            _issues[0].AirDate = airDate;
            var parsed = Parser.Parser.ParseTitle($"30.Stone.{airDate}.1080p.WEB-DL.H264-Newsarr");
            parsed.Should().NotBeNull();

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssue(_newspaper.Id, airDate, null))
                  .Returns(_issues[0]);

            Subject.Map(parsed, _newspaper).Issues.Should().ContainSingle().Which.Should().Be(_issues[0]);
        }

        [Test]
        public void should_not_match_early_daily_release_without_matching_issue_metadata()
        {
            GivenDailyNewspaper();
            var airDate = DateTime.Today.AddDays(7).ToString(Issue.AIR_DATE_FORMAT);
            var parsed = Parser.Parser.ParseTitle($"30.Stone.{airDate}.1080p.WEB-DL.H264-Newsarr");
            parsed.Should().NotBeNull();

            Subject.Map(parsed, _newspaper).Issues.Should().BeEmpty();
        }

        private void GivenDailyParseResult()
        {
            _parsedIssueInfo.AirDate = DateTime.Today.ToString(Issue.AIR_DATE_FORMAT);
        }

        private void GivenSceneNumberingNewspaper()
        {
            _newspaper.UseSceneNumbering = true;
        }

        private void GivenAbsoluteNumberingNewspaper()
        {
            _parsedIssueInfo.AbsoluteIssueNumbers = [1];
        }

        private void GivenFullSeason()
        {
            _parsedIssueInfo.FullSeason = true;
            _parsedIssueInfo.IssueNumbers = Array.Empty<int>();
        }

        private void GivenNewspaperIssues(params List<Issue>[] issues)
        {
            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(_newspaper.Id))
                  .Returns(issues.SelectMany(e => e).ToList());
        }

        private void GivenSceneMappings(Dictionary<int, SceneMapping> sceneMappings)
        {
            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMappings(It.IsAny<string>(), It.IsAny<string>(), _newspaper.TvdbId, It.IsAny<IEnumerable<int>>()))
                  .Returns(sceneMappings);
        }

        private List<Issue> GivenSeasonIssues(int seasonNumber, int count)
        {
            return Builder<Issue>.CreateListOfSize(count)
                                   .All()
                                   .With(e => e.SeasonNumber = seasonNumber)
                                   .TheFirst(count)
                                   .With((e, i) => e.Id = (seasonNumber * 100) + i)
                                   .Build()
                                   .ToList();
        }

        [Test]
        public void should_get_daily_issue_issue_when_search_criteria_is_null()
        {
            GivenDailyNewspaper();
            GivenDailyParseResult();

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(It.IsAny<int>(), It.IsAny<string>(), null), Times.Once());
        }

        [Test]
        public void should_use_search_criteria_issue_when_it_matches_daily()
        {
            GivenDailyNewspaper();
            GivenDailyParseResult();

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, _singleIssueSearchCriteria);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(It.IsAny<int>(), It.IsAny<string>(), null), Times.Never());
        }

        [Test]
        public void should_fallback_to_daily_issue_lookup_when_search_criteria_issue_doesnt_match()
        {
            GivenDailyNewspaper();
            _parsedIssueInfo.AirDate = DateTime.Today.AddDays(-5).ToString(Issue.AIR_DATE_FORMAT);

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, _singleIssueSearchCriteria);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(It.IsAny<int>(), It.IsAny<string>(), null), Times.Once());
        }

        [Test]
        public void should_get_daily_issue_issue_should_lookup_including_daily_part()
        {
            GivenDailyNewspaper();
            GivenDailyParseResult();
            _parsedIssueInfo.DailyPart = 1;

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(It.IsAny<int>(), It.IsAny<string>(), 1), Times.Once());
        }

        [Test]
        public void should_use_search_criteria_issue_when_it_matches_absolute()
        {
            GivenAbsoluteNumberingNewspaper();

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssuesBySceneNumbering(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns([]);

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, _singleIssueSearchCriteria);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(It.IsAny<int>(), It.IsAny<string>(), null), Times.Never());
        }

        [Test]
        public void should_use_scene_numbering_when_newspaper_uses_scene_numbering()
        {
            GivenSceneNumberingNewspaper();

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_match_search_criteria_by_scene_numbering()
        {
            GivenSceneNumberingNewspaper();

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, _singleIssueSearchCriteria);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_fallback_to_findIssue_when_search_criteria_match_fails_for_scene_numbering()
        {
            GivenSceneNumberingNewspaper();
            _issues.First().SceneIssueNumber = 10;

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, _singleIssueSearchCriteria);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_find_issue()
        {
            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_match_issue_with_search_criteria()
        {
            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, _singleIssueSearchCriteria);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_fallback_to_findIssue_when_search_criteria_match_fails()
        {
            _issues.First().IssueNumber = 10;

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, _singleIssueSearchCriteria);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_look_for_issue_in_season_zero_if_absolute_special()
        {
            GivenAbsoluteNumberingNewspaper();

            _parsedIssueInfo.Special = true;

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), 0, It.IsAny<int>()), Times.Never());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(It.IsAny<int>(), 0, It.IsAny<int>()), Times.Once());
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void should_use_scene_numbering_when_scene_season_number_has_value(int seasonNumber)
        {
            GivenAbsoluteNumberingNewspaper();

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneSeasonNumber(_parsedIssueInfo.NewspaperTitle, It.IsAny<string>()))
                  .Returns(seasonNumber);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()))
                  .Returns([]);

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Once());
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void should_find_issue_by_season_and_scene_absolute_issue_number(int seasonNumber)
        {
            GivenAbsoluteNumberingNewspaper();

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneSeasonNumber(_parsedIssueInfo.NewspaperTitle, It.IsAny<string>()))
                  .Returns(seasonNumber);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()))
                  .Returns([_issues.First()]);

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Never());
        }

        [TestCase(2)]
        [TestCase(20)]
        public void should_find_issue_by_parsed_season_and_absolute_issue_number_when_season_number_is_2_or_higher(int seasonNumber)
        {
            GivenAbsoluteNumberingNewspaper();
            _parsedIssueInfo.SeasonNumbers = [seasonNumber];
            _parsedIssueInfo.IssueNumbers = Array.Empty<int>();

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()))
                  .Returns([_issues.First()]);

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Never());
        }

        [TestCase(2)]
        [TestCase(20)]
        public void should_find_issue_by_parsed_season_and_absolute_issue_number_when_season_number_is_2_or_higher_and_scene_season_number_lookup_failed(int seasonNumber)
        {
            GivenAbsoluteNumberingNewspaper();
            _parsedIssueInfo.SeasonNumbers = [seasonNumber];
            _parsedIssueInfo.IssueNumbers = Array.Empty<int>();

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()))
                  .Returns([]);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssue(It.IsAny<int>(), seasonNumber, It.IsAny<int>()))
                  .Returns(_issues.First());

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Once());
        }

        [TestCase(2)]
        [TestCase(20)]
        public void should_not_find_issue_by_parsed_season_and_absolute_issue_number_when_season_number_is_2_or_higher_and_a_issue_number_was_parsed(int seasonNumber)
        {
            GivenAbsoluteNumberingNewspaper();
            _parsedIssueInfo.SeasonNumbers = [seasonNumber];
            _parsedIssueInfo.IssueNumbers = [1];

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssuesBySceneNumbering(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns([_issues.First()]);

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Never());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Never());
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void should_return_issues_when_scene_absolute_issue_number_returns_multiple_results(int seasonNumber)
        {
            GivenAbsoluteNumberingNewspaper();

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneSeasonNumber(_parsedIssueInfo.NewspaperTitle, It.IsAny<string>()))
                  .Returns(seasonNumber);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()))
                  .Returns(Builder<Issue>.CreateListOfSize(5).Build().ToList());

            var result = Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            result.Should().HaveCount(5);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Never());
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void should_find_issue_by_season_and_absolute_issue_number_when_scene_absolute_issue_number_returns_no_results(int seasonNumber)
        {
            GivenAbsoluteNumberingNewspaper();

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneSeasonNumber(_parsedIssueInfo.NewspaperTitle, It.IsAny<string>()))
                  .Returns(seasonNumber);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()))
                  .Returns([]);

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssuesBySceneNumbering(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(It.IsAny<int>(), seasonNumber, It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_use_tvdb_season_number_when_available_and_a_scene_source()
        {
            const int tvdbSeasonNumber = 5;

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns<string, string, int>((s, r, sn) => new SceneMapping { SceneSeasonNumber = 1, SeasonNumber = tvdbSeasonNumber });

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(_newspaper.Id, _parsedIssueInfo.SeasonNumbers.First(), _parsedIssueInfo.IssueNumbers.First()), Times.Never());

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(_newspaper.Id, tvdbSeasonNumber, _parsedIssueInfo.IssueNumbers.First()), Times.Once());
        }

        [Test]
        public void should_not_use_tvdb_season_number_when_available_for_a_different_season_and_a_scene_source()
        {
            const int tvdbSeasonNumber = 5;

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns<string, string, int>((s, r, sn) => new SceneMapping { SceneSeasonNumber = 101, SeasonNumber = tvdbSeasonNumber });

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(_newspaper.Id, tvdbSeasonNumber, _parsedIssueInfo.IssueNumbers.First()), Times.Never());

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(_newspaper.Id, _parsedIssueInfo.SeasonNumbers.First(), _parsedIssueInfo.IssueNumbers.First()), Times.Once());
        }

        [Test]
        public void should_not_use_tvdb_season_when_not_a_scene_source()
        {
            const int tvdbSeasonNumber = 5;

            Subject.GetIssues(_parsedIssueInfo, _newspaper, false, null);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(_newspaper.Id, tvdbSeasonNumber, _parsedIssueInfo.IssueNumbers.First()), Times.Never());

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(_newspaper.Id, _parsedIssueInfo.SeasonNumbers.First(), _parsedIssueInfo.IssueNumbers.First()), Times.Once());
        }

        [Test]
        public void should_not_use_tvdb_season_when_tvdb_season_number_is_less_than_zero()
        {
            const int tvdbSeasonNumber = -1;

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindSceneMapping(_parsedIssueInfo.NewspaperTitle, It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new SceneMapping { SeasonNumber = tvdbSeasonNumber, SceneSeasonNumber = _parsedIssueInfo.SeasonNumbers.First() });

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(_newspaper.Id, tvdbSeasonNumber, _parsedIssueInfo.IssueNumbers.First()), Times.Never());

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.FindIssue(_newspaper.Id, _parsedIssueInfo.SeasonNumbers.First(), _parsedIssueInfo.IssueNumbers.First()), Times.Once());
        }

        [Test]
        public void should_lookup_full_season_by_season_number_if_newspaper_does_not_use_scene_numbering()
        {
            GivenFullSeason();

            Mocker.GetMock<IIssueService>()
                .Setup(s => s.GetIssuesBySeason(_newspaper.Id, _parsedIssueInfo.SeasonNumbers.First()))
                .Returns(_issues);

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.GetIssuesBySeason(It.IsAny<int>(), It.IsAny<int>()), Times.Once);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.GetIssuesBySceneSeason(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public void should_lookup_full_season_by_scene_season_number_if_newspaper_uses_scene_numbering()
        {
            GivenSceneNumberingNewspaper();
            GivenFullSeason();

            Mocker.GetMock<IIssueService>()
                .Setup(s => s.GetIssuesBySceneSeason(_newspaper.Id, _parsedIssueInfo.SeasonNumbers.First()))
                .Returns(_issues);

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.GetIssuesBySeason(It.IsAny<int>(), It.IsAny<int>()), Times.Never);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.GetIssuesBySceneSeason(It.IsAny<int>(), It.IsAny<int>()), Times.Once);
        }

        [Test]
        public void should_fallback_to_lookup_full_season_by_season_number_if_newspaper_uses_scene_numbering_and_no_epsiodes_are_found_by_scene_season_number()
        {
            GivenSceneNumberingNewspaper();
            GivenFullSeason();

            Mocker.GetMock<IIssueService>()
                .Setup(s => s.GetIssuesBySceneSeason(_newspaper.Id, _parsedIssueInfo.SeasonNumbers.First()))
                .Returns([]);

            Mocker.GetMock<IIssueService>()
                .Setup(s => s.GetIssuesBySeason(_newspaper.Id, _parsedIssueInfo.SeasonNumbers.First()))
                .Returns(_issues);

            Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.GetIssuesBySeason(It.IsAny<int>(), It.IsAny<int>()), Times.Once);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.GetIssuesBySceneSeason(It.IsAny<int>(), It.IsAny<int>()), Times.Once);
        }

        [Test]
        public void should_lookup_every_season_in_a_multi_season_pack()
        {
            GivenFullSeason();
            _parsedIssueInfo.SeasonNumbers = [1, 2, 3];

            GivenNewspaperIssues(GivenSeasonIssues(1, 2), GivenSeasonIssues(2, 3), GivenSeasonIssues(3, 1), GivenSeasonIssues(4, 2));

            var result = Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            result.Select(e => e.SeasonNumber).Should().Equal(1, 1, 2, 2, 2, 3);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.GetIssueByNewspaper(_newspaper.Id), Times.Once);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.GetIssuesBySeason(It.IsAny<int>(), It.IsAny<int>()), Times.Never);

            Mocker.GetMock<IIssueService>()
                .Verify(v => v.GetIssuesBySceneSeason(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public void should_skip_seasons_missing_from_the_newspaper_in_a_multi_season_pack()
        {
            GivenFullSeason();
            _parsedIssueInfo.SeasonNumbers = [1, 2];

            GivenNewspaperIssues(GivenSeasonIssues(1, 2));

            var result = Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            result.Should().HaveCount(2);
        }

        [Test]
        public void should_lookup_every_season_of_a_multi_season_pack_by_scene_season_if_newspaper_uses_scene_numbering()
        {
            GivenSceneNumberingNewspaper();
            GivenFullSeason();
            _parsedIssueInfo.SeasonNumbers = [1, 2];

            var seasonOneIssues = GivenSeasonIssues(1, 2);
            var seasonTwoIssues = GivenSeasonIssues(2, 2);
            var seasonThreeIssues = GivenSeasonIssues(3, 2);

            seasonOneIssues.ForEach(e => e.SceneSeasonNumber = 1);
            seasonTwoIssues.ForEach(e => e.SceneSeasonNumber = 1);
            seasonThreeIssues.ForEach(e => e.SceneSeasonNumber = 2);

            GivenNewspaperIssues(seasonOneIssues, seasonTwoIssues, seasonThreeIssues);

            var result = Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            result.Select(e => e.SeasonNumber).Should().Equal(1, 1, 2, 2, 3, 3);
        }

        [Test]
        public void should_fall_back_to_season_number_for_multi_season_pack_if_no_issues_match_scene_season()
        {
            GivenSceneNumberingNewspaper();
            GivenFullSeason();
            _parsedIssueInfo.SeasonNumbers = [1, 2];

            var seasonOneIssues = GivenSeasonIssues(1, 2);
            seasonOneIssues.ForEach(e => e.SceneSeasonNumber = 1);

            GivenNewspaperIssues(seasonOneIssues, GivenSeasonIssues(2, 2));

            var result = Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            result.Select(e => e.SeasonNumber).Should().Equal(1, 1, 2, 2);
        }

        [Test]
        public void should_map_each_season_of_a_multi_season_pack_with_its_own_scene_mapping()
        {
            GivenFullSeason();
            _parsedIssueInfo.SeasonNumbers = [1, 2];

            GivenSceneMappings(new Dictionary<int, SceneMapping>
            {
                { 2, new SceneMapping { TvdbId = _newspaper.TvdbId, SceneSeasonNumber = 2, SeasonNumber = 5 } }
            });

            GivenNewspaperIssues(GivenSeasonIssues(1, 2), GivenSeasonIssues(2, 2), GivenSeasonIssues(5, 2));

            var result = Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            result.Select(e => e.SeasonNumber).Should().Equal(1, 1, 5, 5);

            Mocker.GetMock<ISceneMappingService>()
                  .Verify(v => v.FindSceneMappings(_parsedIssueInfo.NewspaperTitle, _parsedIssueInfo.ReleaseTitle, _newspaper.TvdbId, _parsedIssueInfo.SeasonNumbers), Times.Once);
        }

        [Test]
        public void should_not_apply_scene_mapping_to_multi_season_pack_if_not_scene_source()
        {
            GivenFullSeason();
            _parsedIssueInfo.SeasonNumbers = [1, 2];

            GivenNewspaperIssues(GivenSeasonIssues(1, 2), GivenSeasonIssues(2, 2));

            var result = Subject.GetIssues(_parsedIssueInfo, _newspaper, false, null);

            result.Select(e => e.SeasonNumber).Should().Equal(1, 1, 2, 2);

            Mocker.GetMock<ISceneMappingService>()
                  .Verify(v => v.FindSceneMappings(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()), Times.Never);
        }

        [Test]
        public void should_not_return_duplicate_issues_when_seasons_of_a_multi_season_pack_map_to_the_same_season()
        {
            GivenFullSeason();
            _parsedIssueInfo.SeasonNumbers = [1, 2];

            GivenSceneMappings(new Dictionary<int, SceneMapping>
            {
                { 1, new SceneMapping { TvdbId = _newspaper.TvdbId, SceneSeasonNumber = 1, SeasonNumber = 3 } },
                { 2, new SceneMapping { TvdbId = _newspaper.TvdbId, SceneSeasonNumber = 2, SeasonNumber = 3 } }
            });

            GivenNewspaperIssues(GivenSeasonIssues(3, 2));

            var result = Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            result.Should().HaveCount(2);
        }

        [Test]
        public void should_map_every_season_of_a_multi_season_pack_with_season_title()
        {
            GivenFullSeason();
            _parsedIssueInfo.SeasonNumbers = [1, 2];
            _parsedIssueInfo.IsSeasonTitle = true;

            var sceneMapping = new SceneMapping { TvdbId = _newspaper.TvdbId, SceneSeasonNumber = 1, SeasonNumber = 1 };

            GivenSceneMappings(new Dictionary<int, SceneMapping>
            {
                { 1, sceneMapping },
                { 2, sceneMapping }
            });

            GivenNewspaperIssues(GivenSeasonIssues(1, 2), GivenSeasonIssues(2, 2));

            var result = Subject.GetIssues(_parsedIssueInfo, _newspaper, true, null);

            result.Select(e => e.SeasonNumber).Should().Equal(1, 1, 2, 2);
        }

        [Test]
        public void should_only_use_first_season_to_find_scene_mapping_of_a_multi_season_pack()
        {
            GivenFullSeason();
            _parsedIssueInfo.SeasonNumbers = [1, 2];

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), 2))
                  .Returns(new SceneMapping { TvdbId = _newspaper.TvdbId + 1, SceneSeasonNumber = 2, SeasonNumber = 2 });

            var result = Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            result.SceneMapping.Should().BeNull();

            Mocker.GetMock<ISceneMappingService>()
                  .Verify(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), 2), Times.Never);
        }

        [Test]
        public void should_only_use_first_season_to_find_tvdb_id_of_a_multi_season_pack()
        {
            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindTvdbId(It.IsAny<string>(), It.IsAny<string>(), 2))
                  .Returns(_newspaper.TvdbId + 1);

            Subject.GetNewspaper("30.Stone.S01-S02.1080p.BluRay.x264-RlsGrp").Should().Be(_newspaper);

            Mocker.GetMock<ISceneMappingService>()
                  .Verify(v => v.FindTvdbId(It.IsAny<string>(), It.IsAny<string>(), 2), Times.Never);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public void should_use_season_zero_when_looking_up_is_partial_special_issue_found_by_title()
        {
            _newspaper.UseSceneNumbering = false;
            _parsedIssueInfo.SeasonNumbers = [1];
            _parsedIssueInfo.IssueNumbers = new int[] { 0 };
            _parsedIssueInfo.ReleaseTitle = "Newspaper.Title.S01E00.My.Special.Issue.1080p.AMZN.WEB-DL.DDP5.1.H264-TEPES";

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssueByTitle(_newspaper.TvdbId, 0, _parsedIssueInfo.ReleaseTitle))
                  .Returns(
                      Builder<Issue>.CreateNew()
                                      .With(e => e.SeasonNumber = 0)
                                      .With(e => e.IssueNumber = 1)
                                      .Build());

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(_newspaper.TvdbId, 0, 1), Times.Once());
        }

        [Test]
        public void should_use_original_parse_result_when_special_issue_lookup_by_title_fails()
        {
            _newspaper.UseSceneNumbering = false;
            _parsedIssueInfo.SeasonNumbers = [1];
            _parsedIssueInfo.IssueNumbers = new int[] { 0 };
            _parsedIssueInfo.ReleaseTitle = "Newspaper.Title.S01E00.My.Special.Issue.1080p.AMZN.WEB-DL.DDP5.1.H264-TEPES";

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.FindIssueByTitle(_newspaper.TvdbId, 0, _parsedIssueInfo.ReleaseTitle))
                  .Returns((Issue)null);

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.FindIssue(_newspaper.TvdbId, _parsedIssueInfo.SeasonNumbers.First(), _parsedIssueInfo.IssueNumbers.First()), Times.Once());
        }
    }
}
