using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public class RefreshNewspaperService : IExecute<RefreshNewspaperCommand>
    {
        private readonly IProvideNewspaperInfo _newspaperInfo;
        private readonly INewspaperService _newspaperService;
        private readonly INewspaperTranslationService _newspaperTranslationService;
        private readonly IRefreshIssueService _refreshIssueService;
        private readonly IPublicationScheduleService _publicationScheduleService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IDiskScanService _diskScanService;
        private readonly ICheckIfNewspaperShouldBeRefreshed _checkIfNewspaperShouldBeRefreshed;
        private readonly IConfigService _configService;
        private readonly ICommandResultReporter _commandResultReporter;
        private readonly Logger _logger;

        public RefreshNewspaperService(IProvideNewspaperInfo newspaperInfo,
                                    INewspaperService newspaperService,
                                    INewspaperTranslationService newspaperTranslationService,
                                    IRefreshIssueService refreshIssueService,
                                    IPublicationScheduleService publicationScheduleService,
                                    IEventAggregator eventAggregator,
                                    IDiskScanService diskScanService,
                                    ICheckIfNewspaperShouldBeRefreshed checkIfNewspaperShouldBeRefreshed,
                                    IConfigService configService,
                                    ICommandResultReporter commandResultReporter,
                                    Logger logger)
        {
            _newspaperInfo = newspaperInfo;
            _newspaperService = newspaperService;
            _newspaperTranslationService = newspaperTranslationService;
            _refreshIssueService = refreshIssueService;
            _publicationScheduleService = publicationScheduleService;
            _eventAggregator = eventAggregator;
            _diskScanService = diskScanService;
            _checkIfNewspaperShouldBeRefreshed = checkIfNewspaperShouldBeRefreshed;
            _configService = configService;
            _commandResultReporter = commandResultReporter;
            _logger = logger;
        }

        private Newspaper RefreshNewspaperInfo(int newspaperId)
        {
            // Get the newspaper before updating, that way any changes made to the newspaper after the refresh started,
            // but before this newspaper was refreshed won't be lost.
            var newspaper = _newspaperService.GetNewspaper(newspaperId);

            _logger.ProgressInfo("Updating {0}", newspaper.Title);

            Newspaper newspaperInfo;

            try
            {
                newspaperInfo = _newspaperInfo.GetNewspaperInfo(newspaper.TvdbId, newspaper.Language, newspaper.SeasonType).Item1;
            }
            catch (NewspaperNotFoundException)
            {
                if (newspaper.Status != NewspaperStatusType.Deleted)
                {
                    newspaper.Status = NewspaperStatusType.Deleted;
                    _newspaperService.UpdateNewspaper(newspaper, publishUpdatedEvent: false);
                    _logger.Debug("Newspaper marked as deleted on tvdb for {0}", newspaper.Title);
                    _eventAggregator.PublishEvent(new NewspaperUpdatedEvent(newspaper));
                }

                throw;
            }

            if (newspaper.TvdbId != newspaperInfo.TvdbId)
            {
                _logger.Warn("Newspaper '{0}' (tvdbid {1}) was replaced with '{2}' (tvdbid {3}), because the original was a duplicate.", newspaper.Title, newspaper.TvdbId, newspaperInfo.Title, newspaperInfo.TvdbId);
                newspaper.TvdbId = newspaperInfo.TvdbId;
            }

            newspaper.Title = newspaperInfo.Title;
            newspaper.Year = newspaperInfo.Year;
            newspaper.TitleSlug = newspaperInfo.TitleSlug;
            newspaper.TvRageId = newspaperInfo.TvRageId;
            newspaper.TvMazeId = newspaperInfo.TvMazeId;
            newspaper.TmdbId = newspaperInfo.TmdbId;
            newspaper.Issn = newspaperInfo.Issn;
            newspaper.IssnL = newspaperInfo.IssnL;
            newspaper.PublicationInterval = newspaperInfo.PublicationInterval;
            newspaper.PublicationDays = newspaperInfo.PublicationDays;
            newspaper.ImdbId = newspaperInfo.ImdbId;
            newspaper.MalIds = newspaperInfo.MalIds;
            newspaper.AniListIds = newspaperInfo.AniListIds;
            newspaper.AirTime = newspaperInfo.AirTime;
            newspaper.Overview = newspaperInfo.Overview;
            newspaper.OriginalLanguage = newspaperInfo.OriginalLanguage;
            newspaper.Status = newspaperInfo.Status;
            newspaper.CleanTitle = newspaperInfo.CleanTitle;
            newspaper.SortTitle = newspaperInfo.SortTitle;
            newspaper.LastInfoSync = DateTime.UtcNow;
            newspaper.Runtime = newspaperInfo.Runtime;
            newspaper.Images = newspaperInfo.Images;
            newspaper.Network = newspaperInfo.Network;
            newspaper.FirstAired = newspaperInfo.FirstAired;
            newspaper.LastAired = newspaperInfo.LastAired;
            newspaper.Ratings = newspaperInfo.Ratings;
            newspaper.Actors = newspaperInfo.Actors;
            newspaper.Genres = newspaperInfo.Genres;
            newspaper.Certification = newspaperInfo.Certification;
            newspaper.OriginalCountry = newspaperInfo.OriginalCountry;
            newspaper.OriginalTitle = newspaperInfo.OriginalTitle;
            newspaper.CleanOriginalTitle = newspaperInfo.CleanOriginalTitle;
            newspaper.SeasonTypes = newspaperInfo.SeasonTypes;

            try
            {
                newspaper.Path = new DirectoryInfo(newspaper.Path).FullName;
                newspaper.Path = newspaper.Path.GetActualCasing();
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Couldn't update newspaper path for " + newspaper.Path);
            }

            var issues = _publicationScheduleService.GetIssues(newspaper,
                DateTime.UtcNow.Date.AddDays(-PublicationScheduleService.HistoryDays),
                DateTime.UtcNow.Date.AddDays(PublicationScheduleService.FutureDays));

            newspaper.Seasons = UpdateSeasons(newspaper, _publicationScheduleService.GetSeasons(issues));

            _newspaperService.UpdateNewspaper(newspaper, publishUpdatedEvent: false);
            _newspaperTranslationService.UpdateTranslations(newspaper.Id, newspaperInfo.Translations);
            _refreshIssueService.RefreshIssueInfo(newspaper, issues);

            _logger.Debug("Finished newspaper refresh for {0}", newspaper.Title);
            _eventAggregator.PublishEvent(new NewspaperUpdatedEvent(newspaper));

            return newspaper;
        }

        private List<Season> UpdateSeasons(Newspaper newspaper, List<Season> seasons)
        {
            seasons = seasons.DistinctBy(s => s.SeasonNumber).ToList();

            foreach (var season in seasons)
            {
                var existingSeason = newspaper.Seasons.FirstOrDefault(s => s.SeasonNumber == season.SeasonNumber);

                if (existingSeason == null)
                {
                    if (season.SeasonNumber == 0)
                    {
                        _logger.Debug("Ignoring season 0 for newspaper [{0}] {1} by default", newspaper.TvdbId, newspaper.Title);
                        season.Monitored = false;
                        continue;
                    }

                    var monitorNewSeasons = newspaper.MonitorNewItems == NewItemMonitorTypes.All;

                    _logger.Debug("New season ({0}) for newspaper: [{1}] {2}, setting monitored to {3}", season.SeasonNumber, newspaper.TvdbId, newspaper.Title, monitorNewSeasons.ToString().ToLowerInvariant());
                    season.Monitored = monitorNewSeasons;
                }
                else
                {
                    season.Monitored = existingSeason.Monitored;
                }
            }

            return seasons;
        }

        private void RescanNewspaper(Newspaper newspaper, bool isNew, CommandTrigger trigger)
        {
            var rescanAfterRefresh = _configService.RescanAfterRefresh;

            if (isNew)
            {
                _logger.Trace("Forcing rescan of {0}. Reason: New newspaper", newspaper);
            }
            else if (rescanAfterRefresh == RescanAfterRefreshType.Never)
            {
                _logger.Trace("Skipping rescan of {0}. Reason: never rescan after refresh", newspaper);
                _eventAggregator.PublishEvent(new NewspaperScanSkippedEvent(newspaper, NewspaperScanSkippedReason.NeverRescanAfterRefresh));

                return;
            }
            else if (rescanAfterRefresh == RescanAfterRefreshType.AfterManual && trigger != CommandTrigger.Manual)
            {
                _logger.Trace("Skipping rescan of {0}. Reason: not after automatic scans", newspaper);
                _eventAggregator.PublishEvent(new NewspaperScanSkippedEvent(newspaper, NewspaperScanSkippedReason.RescanAfterManualRefreshOnly));

                return;
            }

            try
            {
                _diskScanService.Scan(newspaper);
            }
            catch (Exception e)
            {
                _logger.Error(e, "Couldn't rescan newspaper {0}", newspaper);
            }
        }

        private void UpdateTags(Newspaper newspaper)
        {
            var tagsUpdated = _newspaperService.UpdateAutoTaggingTags(newspaper);

            if (tagsUpdated)
            {
                _newspaperService.UpdateNewspaper(newspaper);
            }
        }

        public void Execute(RefreshNewspaperCommand message)
        {
            var trigger = message.Trigger;
            var isNew = message.IsNewNewspaper;
            _eventAggregator.PublishEvent(new NewspaperRefreshStartingEvent(trigger == CommandTrigger.Manual));

            if (message.NewspaperIds.Any())
            {
                foreach (var newspaperId in message.NewspaperIds)
                {
                    var newspaper = _newspaperService.GetNewspaper(newspaperId);

                    try
                    {
                        newspaper = RefreshNewspaperInfo(newspaperId);
                        UpdateTags(newspaper);
                        RescanNewspaper(newspaper, isNew, trigger);
                    }
                    catch (NewspaperNotFoundException)
                    {
                        _logger.Error("Newspaper '{0}' (tvdbid {1}) was not found, it may have been removed from TheTVDB.", newspaper.Title, newspaper.TvdbId);

                        // Mark the result as indeterminate so it's not marked as a full success,
                        // but we can still process other newspaper if needed.
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                    }
                    catch (Exception e)
                    {
                        _logger.Error(e, "Couldn't refresh info for {0}", newspaper);
                        UpdateTags(newspaper);
                        RescanNewspaper(newspaper, isNew, trigger);

                        // Mark the result as indeterminate so it's not marked as a full success,
                        // but we can still process other newspaper if needed.
                        _commandResultReporter.Report(CommandResult.Indeterminate);
                    }
                }
            }
            else
            {
                var allNewspaper = _newspaperService.GetAllNewspaper().OrderBy(c => c.SortTitle).ToList();

                foreach (var newspaper in allNewspaper)
                {
                    var newspaperLocal = newspaper;
                    if (trigger == CommandTrigger.Manual || _checkIfNewspaperShouldBeRefreshed.ShouldRefresh(newspaperLocal))
                    {
                        try
                        {
                            newspaperLocal = RefreshNewspaperInfo(newspaperLocal.Id);
                        }
                        catch (NewspaperNotFoundException)
                        {
                            _logger.Error("Newspaper '{0}' (tvdbid {1}) was not found, it may have been removed from TheTVDB.", newspaperLocal.Title, newspaperLocal.TvdbId);
                            continue;
                        }
                        catch (Exception e)
                        {
                            _logger.Error(e, "Couldn't refresh info for {0}", newspaperLocal);
                        }

                        UpdateTags(newspaperLocal);
                        RescanNewspaper(newspaperLocal, false, trigger);
                    }
                    else
                    {
                        _logger.Info("Skipping refresh of newspaper: {0}", newspaperLocal.Title);
                        UpdateTags(newspaperLocal);
                        RescanNewspaper(newspaperLocal, false, trigger);
                    }
                }
            }

            _eventAggregator.PublishEvent(new NewspaperRefreshCompleteEvent());
        }
    }
}
