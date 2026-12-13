using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DataAugmentation.Xem;
using NzbDrone.Core.DataAugmentation.Xem.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DataAugmentation.SceneNumbering
{
    [TestFixture]
    public class XemServiceFixture : CoreTest<XemService>
    {
        private Newspaper _newspaper;
        private List<int> _theXemNewspaperIds;
        private List<XemSceneTvdbMapping> _theXemTvdbMappings;
        private List<Issue> _issues;

        [SetUp]
        public void SetUp()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                .With(v => v.TvdbId = 10)
                .With(v => v.UseSceneNumbering = false)
                .With(v => v.SeasonType = SeasonType.Official)
                .BuildNew();

            _theXemNewspaperIds = new List<int> { 120 };
            Mocker.GetMock<IXemProxy>()
                  .Setup(v => v.GetXemNewspaperIds())
                  .Returns(_theXemNewspaperIds);

            _theXemTvdbMappings = new List<XemSceneTvdbMapping>();
            Mocker.GetMock<IXemProxy>()
                  .Setup(v => v.GetSceneTvdbMappings(10))
                  .Returns(_theXemTvdbMappings);

            _issues = new List<Issue>();
            _issues.Add(new Issue { SeasonNumber = 1, IssueNumber = 1 });
            _issues.Add(new Issue { SeasonNumber = 1, IssueNumber = 2 });
            _issues.Add(new Issue { SeasonNumber = 2, IssueNumber = 1 });
            _issues.Add(new Issue { SeasonNumber = 2, IssueNumber = 2 });
            _issues.Add(new Issue { SeasonNumber = 2, IssueNumber = 3 });
            _issues.Add(new Issue { SeasonNumber = 2, IssueNumber = 4 });
            _issues.Add(new Issue { SeasonNumber = 2, IssueNumber = 5 });
            _issues.Add(new Issue { SeasonNumber = 3, IssueNumber = 1 });
            _issues.Add(new Issue { SeasonNumber = 3, IssueNumber = 2 });

            Mocker.GetMock<IIssueService>()
                  .Setup(v => v.GetIssueByNewspaper(It.IsAny<int>()))
                  .Returns(_issues);
        }

        private void GivenTvdbMappings()
        {
            _theXemNewspaperIds.Add(10);

            AddTvdbMapping(1, 1, 1, 1, 1, 1); // 1x01 -> 1x01
            AddTvdbMapping(2, 1, 2, 2, 1, 2); // 1x02 -> 1x02
            AddTvdbMapping(3, 2, 1, 3, 2, 1); // 2x01 -> 2x01
            AddTvdbMapping(4, 2, 2, 4, 2, 2); // 2x02 -> 2x02
            AddTvdbMapping(5, 2, 3, 5, 2, 3); // 2x03 -> 2x03
            AddTvdbMapping(6, 3, 1, 6, 2, 4); // 3x01 -> 2x04
            AddTvdbMapping(7, 3, 2, 7, 2, 5); // 3x02 -> 2x05
        }

        private void GivenExistingMapping()
        {
            _newspaper.UseSceneNumbering = true;

            _issues[0].SceneSeasonNumber = 1;
            _issues[0].SceneIssueNumber = 1;
            _issues[1].SceneSeasonNumber = 1;
            _issues[1].SceneIssueNumber = 2;
            _issues[2].SceneSeasonNumber = 2;
            _issues[2].SceneIssueNumber = 1;
            _issues[3].SceneSeasonNumber = 2;
            _issues[3].SceneIssueNumber = 2;
            _issues[4].SceneSeasonNumber = 2;
            _issues[4].SceneIssueNumber = 3;
            _issues[5].SceneSeasonNumber = 3;
            _issues[5].SceneIssueNumber = 1;
            _issues[6].SceneSeasonNumber = 3;
            _issues[6].SceneIssueNumber = 1;
        }

        private void AddTvdbMapping(int sceneAbsolute, int sceneSeason, int sceneIssue, int tvdbAbsolute, int tvdbSeason, int tvdbIssue)
        {
            _theXemTvdbMappings.Add(new XemSceneTvdbMapping
            {
                Scene = new XemValues { Absolute = sceneAbsolute, Season = sceneSeason, Issue = sceneIssue },
                Tvdb  = new XemValues { Absolute = tvdbAbsolute, Season = tvdbSeason, Issue = tvdbIssue },
            });
        }

        [Test]
        public void should_not_fetch_scenenumbering_if_not_listed()
        {
            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            Mocker.GetMock<IXemProxy>()
                  .Verify(v => v.GetSceneTvdbMappings(10), Times.Never());

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.IsAny<Newspaper>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_fetch_scenenumbering()
        {
            GivenTvdbMappings();

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.UseSceneNumbering == true), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_clear_scenenumbering_if_removed_from_thexem()
        {
            GivenExistingMapping();

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.IsAny<Newspaper>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_not_clear_scenenumbering_if_no_results_at_all_from_thexem()
        {
            GivenExistingMapping();

            _theXemNewspaperIds.Clear();

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.IsAny<Newspaper>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_clear_scenenumbering_if_thexem_throws()
        {
            GivenExistingMapping();

            Mocker.GetMock<IXemProxy>()
                  .Setup(v => v.GetXemNewspaperIds())
                  .Throws(new InvalidOperationException());

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.IsAny<Newspaper>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_flag_unknown_future_issues_if_existing_season_is_mapped()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Tvdb.Season == 2 && v.Tvdb.Issue == 5);

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            var issue = _issues.First(v => v.SeasonNumber == 2 && v.IssueNumber == 5);

            issue.UnverifiedSceneNumbering.Should().BeTrue();
        }

        [Test]
        public void should_flag_unknown_future_season_if_future_season_is_shifted()
        {
            GivenTvdbMappings();

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            var issue = _issues.First(v => v.SeasonNumber == 3 && v.IssueNumber == 1);

            issue.UnverifiedSceneNumbering.Should().BeTrue();
        }

        [Test]
        public void should_not_flag_unknown_future_season_if_future_season_is_not_shifted()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Scene.Season == 3);

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            var issue = _issues.First(v => v.SeasonNumber == 3 && v.IssueNumber == 1);

            issue.UnverifiedSceneNumbering.Should().BeFalse();
        }

        [Test]
        public void should_not_flag_past_issues_if_not_causing_overlaps()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Scene.Season == 2);

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            var issue = _issues.First(v => v.SeasonNumber == 2 && v.IssueNumber == 1);

            issue.UnverifiedSceneNumbering.Should().BeFalse();
        }

        [Test]
        public void should_flag_past_issues_if_causing_overlap()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Scene.Season == 2 && v.Tvdb.Issue <= 1);
            _theXemTvdbMappings.First(v => v.Scene.Season == 2 && v.Scene.Issue == 2).Scene.Issue = 1;

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            var issue = _issues.First(v => v.SeasonNumber == 2 && v.IssueNumber == 1);

            issue.UnverifiedSceneNumbering.Should().BeTrue();
        }

        [Test]
        public void should_not_extrapolate_season_with_specials()
        {
            GivenTvdbMappings();
            var specialMapping = _theXemTvdbMappings.First(v => v.Tvdb.Season == 2 && v.Tvdb.Issue == 5);
            specialMapping.Tvdb.Season = 0;
            specialMapping.Tvdb.Issue = 1;

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            var issue = _issues.First(v => v.SeasonNumber == 2 && v.IssueNumber == 5);

            issue.UnverifiedSceneNumbering.Should().BeTrue();
            issue.SceneSeasonNumber.Should().NotHaveValue();
            issue.SceneIssueNumber.Should().NotHaveValue();
        }

        [Test]
        public void should_extrapolate_season_with_future_issues()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Tvdb.Season == 2 && v.Tvdb.Issue == 5);

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            var issue = _issues.First(v => v.SeasonNumber == 2 && v.IssueNumber == 5);

            issue.UnverifiedSceneNumbering.Should().BeTrue();
            issue.SceneSeasonNumber.Should().Be(3);
            issue.SceneIssueNumber.Should().Be(2);
        }

        [Test]
        public void should_extrapolate_season_with_shifted_issues()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Tvdb.Season == 2 && v.Tvdb.Issue == 5);
            var dualMapping = _theXemTvdbMappings.First(v => v.Tvdb.Season == 2 && v.Tvdb.Issue == 4);
            dualMapping.Scene.Season = 2;
            dualMapping.Scene.Issue = 3;

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            var issue = _issues.First(v => v.SeasonNumber == 2 && v.IssueNumber == 5);

            issue.UnverifiedSceneNumbering.Should().BeTrue();
            issue.SceneSeasonNumber.Should().Be(2);
            issue.SceneIssueNumber.Should().Be(4);
        }

        [Test]
        public void should_extrapolate_shifted_future_seasons()
        {
            GivenTvdbMappings();

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            var issue = _issues.First(v => v.SeasonNumber == 3 && v.IssueNumber == 2);

            issue.UnverifiedSceneNumbering.Should().BeTrue();
            issue.SceneSeasonNumber.Should().Be(4);
            issue.SceneIssueNumber.Should().Be(2);
        }

        [Test]
        public void should_not_extrapolate_matching_future_seasons()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Scene.Season != 1);

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            var issue = _issues.First(v => v.SeasonNumber == 3 && v.IssueNumber == 2);

            issue.UnverifiedSceneNumbering.Should().BeFalse();
            issue.SceneSeasonNumber.Should().NotHaveValue();
            issue.SceneIssueNumber.Should().NotHaveValue();
        }

        [Test]
        public void should_skip_mapping_when_scene_information_is_all_zero()
        {
            GivenTvdbMappings();

            AddTvdbMapping(0, 0, 0, 8, 3, 1); // 3x01 -> 3x01
            AddTvdbMapping(0, 0, 0, 9, 3, 2); // 3x02 -> 3x02

            Subject.Handle(new NewspaperUpdatedEvent(_newspaper));

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.UpdateIssues(It.Is<List<Issue>>(e => e.Any(c => c.SceneAbsoluteIssueNumber == 0 && c.SceneSeasonNumber == 0 && c.SceneIssueNumber == 0))), Times.Never());
        }
    }
}
