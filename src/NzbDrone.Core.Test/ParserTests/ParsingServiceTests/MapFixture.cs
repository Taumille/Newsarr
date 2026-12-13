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
    public class MapFixture : TestBase<ParsingService>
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
                NewspaperTitleInfo = new NewspaperTitleInfo(),
                SeasonNumbers = [1],
                IssueNumbers = [1],
                Languages = [Language.English]
            };

            _singleIssueSearchCriteria = new SingleIssueSearchCriteria
            {
                Newspaper = _newspaper,
                IssueNumber = _issues.First().IssueNumber,
                SeasonNumber = _issues.First().SeasonNumber,
                Issues = _issues
            };

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMappings(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(new Dictionary<int, SceneMapping>());

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(It.IsAny<int>()))
                  .Returns(new List<Issue>());

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByTvRageId(It.IsAny<int>()))
                  .Returns(new List<Newspaper>());

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByImdbId(It.IsAny<string>()))
                  .Returns(new List<Newspaper>());

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByTmdbId(It.IsAny<int>()))
                  .Returns(new List<Newspaper>());

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Newspaper>());

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new List<Newspaper>());
        }

        private void GivenMatchByNewspaperTitle()
        {
            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Newspaper> { _newspaper });
        }

        private void GivenMatchByTvdbId()
        {
            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                  .Returns(_newspaper);
        }

        private void GivenMatchByTvRageId()
        {
            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByTvRageId(It.IsAny<int>()))
                  .Returns(new List<Newspaper> { _newspaper });
        }

        private void GivenParseResultNewspaperDoesntMatchSearchCriteria()
        {
            _parsedIssueInfo.NewspaperTitle = "Another Name";
        }

        [Test]
        public void should_lookup_newspaper_by_name()
        {
            GivenMatchByNewspaperTitle();

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_use_tvdbid_when_newspaper_title_lookup_fails()
        {
            GivenMatchByTvdbId();

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_use_tvrageid_when_newspaper_title_lookup_fails()
        {
            GivenMatchByTvRageId();

            Subject.Map(_parsedIssueInfo, 0, _newspaper.TvRageId, null, 0);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_not_use_tvrageid_when_scene_naming_exception_exists()
        {
            GivenMatchByTvRageId();

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new SceneMapping { TvdbId = 10 });

            var result = Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Never());

            result.Newspaper.Should().BeNull();
        }

        [Test]
        public void should_use_search_criteria_newspaper_title()
        {
            GivenMatchByNewspaperTitle();

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_FindByTitle_when_search_criteria_matching_fails()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            Subject.Map(_parsedIssueInfo, 10, 10, null, 0, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_FindByTitle_using_year_when_FindByTitle_matching_fails()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            _parsedIssueInfo.NewspaperTitleInfo = new NewspaperTitleInfo
            {
                Title = "Newspaper Title 2017",
                TitleWithoutYear = "Newspaper Title",
                Year = 2017
            };

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindAllByTitle(_parsedIssueInfo.NewspaperTitleInfo.TitleWithoutYear, _parsedIssueInfo.NewspaperTitleInfo.Year))
                  .Returns(new List<Newspaper> { _newspaper });

            Subject.Map(_parsedIssueInfo, 10, 10, null, 0, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_FindByTvdbId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            Subject.Map(_parsedIssueInfo, 10, 10, null, 0, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_FindByTvRageId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            Subject.Map(_parsedIssueInfo, 0, 10, null, 0, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_not_FindByTvRageId_when_search_criteria_and_FindByTitle_matching_fails_and_tvdb_id_is_specified()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            Subject.Map(_parsedIssueInfo, 10, 10, null, 0, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_FindByImdbId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            Subject.Map(_parsedIssueInfo, 0, 0, "tt12345", 0, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.FindByImdbId(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_not_FindByImdbId_when_search_criteria_and_FindByTitle_matching_fails_and_tvdb_id_is_specified()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            Subject.Map(_parsedIssueInfo, 10, 10, "tt12345", 0, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.FindByImdbId(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_FindByTmdbId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            Subject.Map(_parsedIssueInfo, 0, 0, null, 12345, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.FindByTmdbId(12345), Times.Once());
        }

        [Test]
        public void should_not_FindByTmdbId_when_tvdb_id_is_specified()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            Subject.Map(_parsedIssueInfo, 10, 0, null, 12345, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.FindByTmdbId(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_match_search_criteria_newspaper_by_tmdb_id()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            _singleIssueSearchCriteria.Newspaper.TmdbId = 12345;

            var result = Subject.Map(_parsedIssueInfo, 0, 0, null, 12345, _singleIssueSearchCriteria);

            result.Newspaper.Should().Be(_singleIssueSearchCriteria.Newspaper);
            result.NewspaperMatchType.Should().Be(NewspaperMatchType.Id);
        }

        [Test]
        public void should_find_newspaper_by_tmdb_id_when_title_does_not_match()
        {
            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByTmdbId(12345))
                  .Returns(new List<Newspaper> { _newspaper });

            var result = Subject.Map(_parsedIssueInfo, 0, 0, null, 12345);

            result.Newspaper.Should().Be(_newspaper);
            result.NewspaperMatchType.Should().Be(NewspaperMatchType.Id);
        }

        [Test]
        public void should_report_ambiguous_newspaper_when_multiple_newspaper_share_a_tmdb_id_and_title_does_not_match()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .With(s => s.Id = 2)
                                        .With(s => s.CleanTitle = "newspapera")
                                        .Build();

            var otherNewspaper = Builder<Newspaper>.CreateNew()
                                             .With(s => s.Id = 3)
                                             .With(s => s.CleanTitle = "newspaperb")
                                             .Build();

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByTmdbId(12345))
                  .Returns(new List<Newspaper> { newspaper, otherNewspaper });

            var result = Subject.Map(_parsedIssueInfo, 0, 0, null, 12345);

            result.Newspaper.Should().BeNull();
            result.AmbiguousNewspaper.Should().BeEquivalentTo(new[] { newspaper, otherNewspaper });
        }

        [Test]
        public void should_use_tvdbid_matching_when_alias_is_found()
        {
            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindTvdbId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(_newspaper.TvdbId);

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_tvrageid_match_from_search_criteria_when_title_match_fails()
        {
            GivenParseResultNewspaperDoesntMatchSearchCriteria();

            Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, _singleIssueSearchCriteria);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_scene_season_number_from_xem_mapping_if_alias_matches_a_specific_season_number()
        {
            _parsedIssueInfo.SeasonNumbers = [1];

            var sceneMapping = new SceneMapping
            {
                Type = "XemService",
                SceneSeasonNumber = 2
            };

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindSceneMapping(_parsedIssueInfo.NewspaperTitle, _parsedIssueInfo.ReleaseTitle, _parsedIssueInfo.SeasonNumbers.First()))
                .Returns(sceneMapping);

            var result = Subject.Map(_parsedIssueInfo, _newspaper);

            result.MappedSeasonNumber.Should().Be(sceneMapping.SceneSeasonNumber);
        }

        [Test]
        public void should_not_use_scene_season_number_from_xem_mapping_if_alias_matches_a_specific_season_number_but_did_not_parse_season_1()
        {
            _parsedIssueInfo.SeasonNumbers = [2];

            var sceneMapping = new SceneMapping
            {
                Type = "XemService",
                SceneSeasonNumber = 2
            };

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindSceneMapping(_parsedIssueInfo.NewspaperTitle, _parsedIssueInfo.ReleaseTitle, _parsedIssueInfo.SeasonNumbers.First()))
                .Returns(sceneMapping);

            var result = Subject.Map(_parsedIssueInfo, _newspaper);

            result.MappedSeasonNumber.Should().Be(sceneMapping.SceneSeasonNumber);
        }

        [Test]
        public void should_use_tvdbid_matching_when_alias_without_year_is_found()
        {
            var alias = "Newspaper Alias";

            _parsedIssueInfo.NewspaperTitle = $"{alias} {_newspaper.Year}";
            _parsedIssueInfo.NewspaperTitleInfo.TitleWithoutYear = alias;
            _parsedIssueInfo.NewspaperTitleInfo.Year = _newspaper.Year;

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindTvdbId(alias, It.IsAny<string>(), It.IsAny<int>()))
                .Returns(_newspaper.TvdbId);

            Mocker.GetMock<INewspaperService>()
                .Setup(s => s.FindByTvdbId(_newspaper.Id))
                .Returns(_newspaper);

            var result = Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId, null);

            result.Newspaper.Should().Be(_newspaper);

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_not_use_tvdbid_matching_when_alias_without_year_is_found_with_wrong_year()
        {
            var alias = "Newspaper Alias";

            _parsedIssueInfo.NewspaperTitle = $"{alias} {_newspaper.Year}";
            _parsedIssueInfo.NewspaperTitleInfo.TitleWithoutYear = alias;
            _parsedIssueInfo.NewspaperTitleInfo.Year = _newspaper.Year + 1;

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindTvdbId(alias, It.IsAny<string>(), It.IsAny<int>()))
                .Returns(_newspaper.TvdbId);

            Mocker.GetMock<INewspaperService>()
                .Setup(s => s.FindByTvdbId(_newspaper.Id))
                .Returns(_newspaper);

            var result = Subject.Map(_parsedIssueInfo, 0, 0, "", 0, null);

            result.Newspaper.Should().BeNull();

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_use_year_when_looking_up_by_all_titles_in_release_title()
        {
            var alias = "Newspaper Alias";
            var title = "Newspaper Title";

            _parsedIssueInfo.NewspaperTitle = $"Newspaper Title AKA Newspaper Alias {_newspaper.Year}";
            _parsedIssueInfo.NewspaperTitleInfo.AllTitles = [
                title,
                alias
            ];
            _parsedIssueInfo.NewspaperTitleInfo.Year = _newspaper.Year;

            Mocker.GetMock<INewspaperService>()
                .Setup(s => s.FindAllByTitle(title, _newspaper.Year))
                .Returns(new List<Newspaper> { _newspaper });

            var result = Subject.Map(_parsedIssueInfo, 0, 0, "", 0, null);

            result.Newspaper.Should().Be(_newspaper);
        }

        [Test]
        public void should_use_title_with_year_when_looking_up_by_all_titles_in_release_title()
        {
            var alias = "Newspaper Alias";
            var title = "Newspaper Title";

            _parsedIssueInfo.NewspaperTitle = $"Newspaper Title AKA Newspaper Alias {_newspaper.Year}";
            _parsedIssueInfo.NewspaperTitleInfo.AllTitles = [
                title,
                alias
            ];
            _parsedIssueInfo.NewspaperTitleInfo.Year = _newspaper.Year;

            Mocker.GetMock<INewspaperService>()
                .Setup(s => s.FindAllByTitle($"{title} {_newspaper.Year}"))
                .Returns(new List<Newspaper> { _newspaper });

            var result = Subject.Map(_parsedIssueInfo, 0, 0, "", 0, null);

            result.Newspaper.Should().Be(_newspaper);
        }

        [Test]
        public void should_not_have_a_mapped_season_number_when_the_scene_mapping_has_no_season()
        {
            GivenMatchByNewspaperTitle();

            _parsedIssueInfo.SeasonNumbers = [];
            _parsedIssueInfo.IsSeasonTitle = true;
            _parsedIssueInfo.IssueNumbers = [];

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new SceneMapping { TvdbId = _newspaper.TvdbId });

            var result = Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            result.MappedSeasonNumber.Should().BeNull();
        }

        [Test]
        public void should_ignore_scene_mapping_for_multi_season_pack_when_newspaper_uses_non_official_season_order()
        {
            GivenMatchByTvdbId();

            _newspaper.SeasonType = "dvd";
            _parsedIssueInfo.SeasonNumbers = [1, 2];
            _parsedIssueInfo.IssueNumbers = [];
            _parsedIssueInfo.FullSeason = true;

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new SceneMapping { TvdbId = _newspaper.TvdbId, SceneSeasonNumber = 1, SeasonNumber = 3 });

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(_newspaper.Id))
                  .Returns([new Issue { Id = 1, SeasonNumber = 1 }, new Issue { Id = 2, SeasonNumber = 2 }, new Issue { Id = 3, SeasonNumber = 3 }]);

            var result = Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            result.MappedSeasonNumber.Should().Be(1);
            result.SceneMapping.Should().BeNull();
            result.Issues.Select(e => e.SeasonNumber).Should().Equal(1, 2);

            Mocker.GetMock<ISceneMappingService>()
                  .Verify(v => v.FindSceneMappings(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()), Times.Never);
        }

        [Test]
        public void should_not_apply_xem_mapping_of_later_season_to_first_season_of_multi_season_pack()
        {
            GivenMatchByTvdbId();

            _parsedIssueInfo.SeasonNumbers = [1, 2];
            _parsedIssueInfo.IssueNumbers = [];
            _parsedIssueInfo.FullSeason = true;

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), 2))
                  .Returns(new SceneMapping { TvdbId = _newspaper.TvdbId, Type = "XemService", SceneSeasonNumber = 2, SeasonNumber = 2 });

            var result = Subject.Map(_parsedIssueInfo, _newspaper.TvdbId, _newspaper.TvRageId, _newspaper.ImdbId, _newspaper.TmdbId);

            result.MappedSeasonNumber.Should().Be(1);
            result.SceneMapping.Should().BeNull();
        }

        [Test]
        public void should_report_ambiguous_newspaper_when_title_matches_multiple_newspaper()
        {
            var otherNewspaper = Builder<Newspaper>.CreateNew()
                                             .With(s => s.Id = 2)
                                             .Build();

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Newspaper> { _newspaper, otherNewspaper });

            var result = Subject.Map(_parsedIssueInfo, 0, 0, null, 0);

            result.Newspaper.Should().BeNull();
            result.AmbiguousNewspaper.Should().BeEquivalentTo(new[] { _newspaper, otherNewspaper });
        }

        [Test]
        public void should_match_by_id_when_title_matches_multiple_newspaper()
        {
            var otherNewspaper = Builder<Newspaper>.CreateNew()
                                             .With(s => s.Id = 2)
                                             .Build();

            _newspaper.TvdbId = 81189;

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Newspaper> { _newspaper, otherNewspaper });

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByTvdbId(81189))
                  .Returns(_newspaper);

            var result = Subject.Map(_parsedIssueInfo, 81189, 0, null, 0);

            result.Newspaper.Should().Be(_newspaper);
            result.NewspaperMatchType.Should().Be(NewspaperMatchType.Id);
        }

        [Test]
        public void should_select_newspaper_by_title_when_multiple_newspaper_share_an_imdb_id()
        {
            var otherNewspaper = Builder<Newspaper>.CreateNew()
                                             .With(s => s.Id = 2)
                                             .With(s => s.CleanTitle = "othernewspaper")
                                             .Build();

            _newspaper.CleanTitle = "30stone";

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByImdbId("tt0496424"))
                  .Returns(new List<Newspaper> { otherNewspaper, _newspaper });

            var result = Subject.Map(_parsedIssueInfo, 0, 0, "tt0496424", 0);

            result.Newspaper.Should().Be(_newspaper);
        }

        [Test]
        public void should_report_ambiguous_newspaper_when_multiple_newspaper_share_an_imdb_id_and_title_does_not_match()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .With(s => s.Id = 2)
                                        .With(s => s.CleanTitle = "newspapera")
                                        .Build();

            var otherNewspaper = Builder<Newspaper>.CreateNew()
                                             .With(s => s.Id = 3)
                                             .With(s => s.CleanTitle = "newspaperb")
                                             .Build();

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByImdbId("tt0496424"))
                  .Returns(new List<Newspaper> { newspaper, otherNewspaper });

            var result = Subject.Map(_parsedIssueInfo, 0, 0, "tt0496424", 0);

            result.Newspaper.Should().BeNull();
            result.AmbiguousNewspaper.Should().BeEquivalentTo(new[] { newspaper, otherNewspaper });
        }

        [Test]
        public void should_report_ambiguous_newspaper_when_multiple_newspaper_share_a_tvrage_id_and_title_does_not_match()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .With(s => s.Id = 2)
                                        .With(s => s.CleanTitle = "newspapera")
                                        .Build();

            var otherNewspaper = Builder<Newspaper>.CreateNew()
                                             .With(s => s.Id = 3)
                                             .With(s => s.CleanTitle = "newspaperb")
                                             .Build();

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindByTvRageId(12345))
                  .Returns(new List<Newspaper> { newspaper, otherNewspaper });

            var result = Subject.Map(_parsedIssueInfo, 0, 12345, null, 0);

            result.Newspaper.Should().BeNull();
            result.AmbiguousNewspaper.Should().BeEquivalentTo(new[] { newspaper, otherNewspaper });
        }
    }
}
