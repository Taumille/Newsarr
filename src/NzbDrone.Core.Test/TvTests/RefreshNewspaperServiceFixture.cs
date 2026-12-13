using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class RefreshNewspaperServiceFixture : CoreTest<RefreshNewspaperService>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            var season1 = Builder<Season>.CreateNew()
                                         .With(s => s.SeasonNumber = 1)
                                         .Build();

            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Status = NewspaperStatusType.Continuing)
                                     .With(s => s.Language = Language.English)
                                     .With(s => s.SeasonType = SeasonType.Official)
                                     .With(s => s.Seasons = new List<Season>
                                                            {
                                                                season1
                                                            })
                                     .Build();

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(_newspaper.Id))
                  .Returns(_newspaper);

            Mocker.GetMock<IProvideNewspaperInfo>()
                  .Setup(s => s.GetNewspaperInfo(It.IsAny<int>(), It.IsAny<Language>(), It.IsAny<string>()))
                  .Callback<int, Language, string>((p, _, _) => { throw new NewspaperNotFoundException(p); });

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(_newspaper))
                .Returns(new AutoTaggingChanges());

            Mocker.GetMock<IPublicationScheduleService>()
                  .Setup(s => s.GetIssues(It.IsAny<Newspaper>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                  .Returns(new List<Issue>());

            Mocker.GetMock<IPublicationScheduleService>()
                  .Setup(s => s.GetSeasons(It.IsAny<IEnumerable<Issue>>()))
                  .Returns(new List<Season>());
        }

        private void GivenSeasons(params int[] seasonNumbers)
        {
            Mocker.GetMock<IPublicationScheduleService>()
                  .Setup(s => s.GetSeasons(It.IsAny<IEnumerable<Issue>>()))
                  .Returns(seasonNumbers.Select(n => new Season { SeasonNumber = n, Monitored = true }).ToList());
        }

        private void GivenNewNewspaperInfo(Newspaper newspaper)
        {
            Mocker.GetMock<IProvideNewspaperInfo>()
                  .Setup(s => s.GetNewspaperInfo(_newspaper.TvdbId, Language.English, SeasonType.Official))
                  .Returns(new Tuple<Newspaper, List<Issue>>(newspaper, new List<Issue>()));
        }

        [Test]
        public void should_monitor_new_seasons_automatically_if_monitor_new_items_is_all()
        {
            _newspaper.MonitorNewItems = NewItemMonitorTypes.All;

            GivenNewNewspaperInfo(_newspaper.JsonClone());
            GivenSeasons(1, 2);

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Seasons.Count == 2 && s.Seasons.Single(season => season.SeasonNumber == 2).Monitored == true), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_not_monitor_new_seasons_automatically_if_monitor_new_items_is_none()
        {
            _newspaper.MonitorNewItems = NewItemMonitorTypes.None;

            GivenNewNewspaperInfo(_newspaper.JsonClone());
            GivenSeasons(1, 2);

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Seasons.Count == 2 && s.Seasons.Single(season => season.SeasonNumber == 2).Monitored == false), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_not_monitor_new_special_season_automatically()
        {
            GivenNewNewspaperInfo(_newspaper.JsonClone());
            GivenSeasons(1, 0);

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Seasons.Count == 2 && s.Seasons.Single(season => season.SeasonNumber == 0).Monitored == false), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_update_tvrage_id_if_changed()
        {
            var newNewspaperInfo = _newspaper.JsonClone();
            newNewspaperInfo.TvRageId = _newspaper.TvRageId + 1;

            GivenNewNewspaperInfo(newNewspaperInfo);

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.TvRageId == newNewspaperInfo.TvRageId), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_update_tvmaze_id_if_changed()
        {
            var newNewspaperInfo = _newspaper.JsonClone();
            newNewspaperInfo.TvMazeId = _newspaper.TvMazeId + 1;

            GivenNewNewspaperInfo(newNewspaperInfo);

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.TvMazeId == newNewspaperInfo.TvMazeId), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_update_tmdb_id_if_changed()
        {
            var newNewspaperInfo = _newspaper.JsonClone();
            newNewspaperInfo.TmdbId = _newspaper.TmdbId + 1;

            GivenNewNewspaperInfo(newNewspaperInfo);

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.TmdbId == newNewspaperInfo.TmdbId), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_log_error_if_tvdb_id_not_found()
        {
            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Status == NewspaperStatusType.Deleted), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_mark_as_deleted_if_tvdb_id_not_found()
        {
            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Status == NewspaperStatusType.Deleted), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_remark_as_deleted_if_tvdb_id_not_found()
        {
            _newspaper.Status = NewspaperStatusType.Deleted;

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.UpdateNewspaper(It.IsAny<Newspaper>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_update_if_tvdb_id_changed()
        {
            var newNewspaperInfo = _newspaper.JsonClone();
            newNewspaperInfo.TvdbId = _newspaper.TvdbId + 1;

            GivenNewNewspaperInfo(newNewspaperInfo);

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.TvdbId == newNewspaperInfo.TvdbId), It.IsAny<bool>(), It.IsAny<bool>()));

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_throw_if_duplicate_season_is_in_existing_info()
        {
            _newspaper.Seasons.Add(Builder<Season>.CreateNew()
                                         .With(s => s.SeasonNumber = 2)
                                         .Build());

            _newspaper.Seasons.Add(Builder<Season>.CreateNew()
                                         .With(s => s.SeasonNumber = 2)
                                         .Build());

            GivenNewNewspaperInfo(_newspaper.JsonClone());
            GivenSeasons(1, 2);

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Seasons.Count == 2), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_filter_duplicate_seasons()
        {
            GivenNewNewspaperInfo(_newspaper.JsonClone());
            GivenSeasons(1, 2, 2);

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Seasons.Count == 2), It.IsAny<bool>(), It.IsAny<bool>()));
        }

        [Test]
        public void should_rescan_newspaper_if_updating_fails()
        {
            Mocker.GetMock<IProvideNewspaperInfo>()
                  .Setup(s => s.GetNewspaperInfo(_newspaper.Id, Language.English, SeasonType.Official))
                  .Throws(new IOException());

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<IDiskScanService>()
                  .Verify(v => v.Scan(_newspaper), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_rescan_newspaper_if_updating_fails_with_newspaper_not_found()
        {
            Mocker.GetMock<IProvideNewspaperInfo>()
                  .Setup(s => s.GetNewspaperInfo(_newspaper.Id, Language.English, SeasonType.Official))
                  .Throws(new NewspaperNotFoundException(_newspaper.Id));

            Subject.Execute(new RefreshNewspaperCommand(new List<int> { _newspaper.Id }));

            Mocker.GetMock<IDiskScanService>()
                  .Verify(v => v.Scan(_newspaper), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_update_tags_on_refreshed_newspaper_when_refreshing_all_newspaper()
        {
            var staleNewspaper = Builder<Newspaper>.CreateNew()
                                             .With(s => s.Id = _newspaper.Id)
                                             .Build();

            GivenNewNewspaperInfo(_newspaper.JsonClone());

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetAllNewspaper())
                  .Returns(new List<Newspaper> { staleNewspaper });

            Mocker.GetMock<ICheckIfNewspaperShouldBeRefreshed>()
                  .Setup(s => s.ShouldRefresh(It.IsAny<Newspaper>()))
                  .Returns(true);

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.UpdateAutoTaggingTags(It.IsAny<Newspaper>()))
                  .Returns(true);

            Subject.Execute(new RefreshNewspaperCommand());

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateAutoTaggingTags(_newspaper), Times.Once());

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateAutoTaggingTags(staleNewspaper), Times.Never());

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(staleNewspaper, It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }
    }
}
