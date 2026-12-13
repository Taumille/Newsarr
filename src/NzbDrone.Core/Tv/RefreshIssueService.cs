using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface IRefreshIssueService
    {
        void RefreshIssueInfo(Newspaper newspaper, IEnumerable<Issue> remoteIssues);
    }

    public class RefreshIssueService : IRefreshIssueService
    {
        private readonly IIssueService _issueService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public RefreshIssueService(IIssueService issueService, IEventAggregator eventAggregator, Logger logger)
        {
            _issueService = issueService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void RefreshIssueInfo(Newspaper newspaper, IEnumerable<Issue> remoteIssues)
        {
            _logger.Info("Starting issue info refresh for: {0}", newspaper);
            var successCount = 0;
            var failCount = 0;

            var existingIssues = _issueService.GetIssueByNewspaper(newspaper.Id);
            var seasons = newspaper.Seasons;
            var hasExisting = existingIssues.Any();

            var updateList = new List<Issue>();
            var newList = new List<Issue>();
            var dupeFreeRemoteIssues = remoteIssues.DistinctBy(m => new { m.SeasonNumber, m.IssueNumber }).ToList();

            if (newspaper.NewspaperType == NewspaperTypes.Anime)
            {
                dupeFreeRemoteIssues = MapAbsoluteIssueNumbers(dupeFreeRemoteIssues);
            }

            var orderedIssues = OrderIssues(newspaper, dupeFreeRemoteIssues).ToList();
            var issuesPerSeason = orderedIssues.GroupBy(s => s.SeasonNumber).ToDictionary(g => g.Key, g => g.Count());
            var latestSeason = seasons.MaxBy(s => s.SeasonNumber);

            foreach (var issue in orderedIssues)
            {
                try
                {
                    var issueToUpdate = existingIssues.FirstOrDefault(e => e.SeasonNumber == issue.SeasonNumber && e.IssueNumber == issue.IssueNumber);

                    if (issueToUpdate != null)
                    {
                        existingIssues.Remove(issueToUpdate);
                        updateList.Add(issueToUpdate);

                        // Anime newspaper with newly added absolute issue number
                        if (newspaper.NewspaperType == NewspaperTypes.Anime &&
                            !issueToUpdate.AbsoluteIssueNumber.HasValue &&
                            issue.AbsoluteIssueNumber.HasValue)
                        {
                            issueToUpdate.AbsoluteIssueNumberAdded = true;
                        }
                    }
                    else
                    {
                        issueToUpdate = new Issue();
                        issueToUpdate.Monitored = GetMonitoredStatus(issue, seasons, newspaper);
                        newList.Add(issueToUpdate);
                    }

                    issueToUpdate.NewspaperId = newspaper.Id;
                    issueToUpdate.TvdbId = issue.TvdbId;
                    issueToUpdate.IssueNumber = issue.IssueNumber;
                    issueToUpdate.SeasonNumber = issue.SeasonNumber;
                    issueToUpdate.AbsoluteIssueNumber = issue.AbsoluteIssueNumber;
                    issueToUpdate.AiredAfterSeasonNumber = issue.AiredAfterSeasonNumber;
                    issueToUpdate.AiredBeforeSeasonNumber = issue.AiredBeforeSeasonNumber;
                    issueToUpdate.AiredBeforeIssueNumber = issue.AiredBeforeIssueNumber;
                    issueToUpdate.Title = issue.Title ?? "TBA";
                    issueToUpdate.Overview = issue.Overview;
                    issueToUpdate.AirDate = issue.AirDate;
                    issueToUpdate.AirDateUtc = issue.AirDateUtc;
                    issueToUpdate.Runtime = issue.Runtime;
                    issueToUpdate.FinaleType = issue.FinaleType;
                    issueToUpdate.Ratings = issue.Ratings;
                    issueToUpdate.Images = issue.Images;

                    // TheTVDB has a severe lack of season/newspaper finales, this helps smooth out that limitation so they can be displayed in the UI
                    if (newspaper.Status == NewspaperStatusType.Ended &&
                        issueToUpdate.FinaleType == null &&
                        issueToUpdate.SeasonNumber > 0 &&
                        issueToUpdate.SeasonNumber == latestSeason.SeasonNumber &&
                        issueToUpdate.IssueNumber > 1 &&
                        issueToUpdate.IssueNumber == issuesPerSeason[issueToUpdate.SeasonNumber] &&
                        issueToUpdate.AirDateUtc.HasValue &&
                        issueToUpdate.AirDateUtc.Value.After(DateTime.UtcNow.AddDays(-14)) &&
                        orderedIssues.None(e => e.SeasonNumber == latestSeason.SeasonNumber && e.FinaleType != null))
                    {
                        issueToUpdate.FinaleType = "newspaper";
                    }

                    successCount++;
                }
                catch (Exception e)
                {
                    _logger.Fatal(e, "An error has occurred while updating issue info for newspaper {0}. {1}", newspaper, issue);
                    failCount++;
                }
            }

            UnmonitorReaddedIssues(newspaper, newList, hasExisting);

            var allIssues = new List<Issue>();
            allIssues.AddRange(newList);
            allIssues.AddRange(updateList);

            AdjustMultiIssueAirTime(newspaper, allIssues);
            AdjustDirectToDvdAirDate(newspaper, allIssues);

            _issueService.DeleteMany(existingIssues);
            _issueService.UpdateMany(updateList);
            _issueService.InsertMany(newList);

            _eventAggregator.PublishEvent(new IssueInfoRefreshedEvent(newspaper, newList, updateList, existingIssues));

            if (failCount != 0)
            {
                _logger.Info("Finished issue refresh for newspaper: {0}. Successful: {1} - Failed: {2} ",
                    newspaper.Title,
                    successCount,
                    failCount);
            }
            else
            {
                _logger.Info("Finished issue refresh for newspaper: {0}.", newspaper);
            }
        }

        private bool GetMonitoredStatus(Issue issue, IEnumerable<Season> seasons, Newspaper newspaper)
        {
            if (issue.IssueNumber == 0 && issue.SeasonNumber != 1)
            {
                return false;
            }

            var season = seasons.SingleOrDefault(c => c.SeasonNumber == issue.SeasonNumber);
            return season == null || season.Monitored;
        }

        private void UnmonitorReaddedIssues(Newspaper newspaper, List<Issue> issues, bool hasExisting)
        {
            if (newspaper.AddOptions != null)
            {
                return;
            }

            var threshold = DateTime.UtcNow.AddDays(-14);

            var oldIssues = issues.Where(e => e.AirDateUtc.HasValue && e.AirDateUtc.Value.Before(threshold)).ToList();

            if (oldIssues.Any())
            {
                if (hasExisting)
                {
                    _logger.Warn("Show {0} ({1}) had {2} old issues appear, please check monitored status.", newspaper.TvdbId, newspaper.Title, oldIssues.Count);
                }
                else
                {
                    threshold = DateTime.UtcNow.AddDays(-1);

                    foreach (var issue in issues)
                    {
                        if (issue.AirDateUtc.HasValue && issue.AirDateUtc.Value.Before(threshold))
                        {
                            issue.Monitored = false;
                        }
                    }

                    _logger.Warn("Show {0} ({1}) had {2} old issues appear, unmonitored aired issues to prevent unexpected downloads.", newspaper.TvdbId, newspaper.Title, oldIssues.Count);
                }
            }
        }

        private void AdjustMultiIssueAirTime(Newspaper newspaper, IEnumerable<Issue> allIssues)
        {
            var groups = allIssues.Where(c => c.AirDateUtc.HasValue)
                                    .GroupBy(e => new { e.SeasonNumber, e.AirDate })
                                    .Where(g => g.Count() > 1)
                                    .ToList();

            foreach (var group in groups)
            {
                if (group.Key.SeasonNumber != 0 && group.Count() > 3)
                {
                    _logger.Debug("Not adjusting multi-issue air times for newspaper {0} season {1} since more than 3 issues 'aired' on the same day", newspaper.Title, group.Key.SeasonNumber);
                    continue;
                }

                var issueCount = 0;

                foreach (var issue in group.OrderBy(e => e.SeasonNumber).ThenBy(e => e.IssueNumber))
                {
                    issue.AirDateUtc = issue.AirDateUtc.Value.AddMinutes(newspaper.Runtime * issueCount);
                    issueCount++;
                }
            }
        }

        private void AdjustDirectToDvdAirDate(Newspaper newspaper, IList<Issue> allIssues)
        {
            if (newspaper.Status == NewspaperStatusType.Ended && allIssues.All(v => !v.AirDateUtc.HasValue) && newspaper.FirstAired.HasValue)
            {
                foreach (var issue in allIssues)
                {
                    issue.AirDateUtc = newspaper.FirstAired;
                    issue.AirDate = newspaper.FirstAired.Value.ToString("yyyy-MM-dd");
                }
            }
        }

        private List<Issue> MapAbsoluteIssueNumbers(List<Issue> remoteIssues)
        {
            // Return all issues with no abs number, but distinct for those with abs number
            return remoteIssues.Where(e => e.AbsoluteIssueNumber.HasValue)
                                 .OrderByDescending(e => e.SeasonNumber)
                                 .DistinctBy(e => e.AbsoluteIssueNumber.Value)
                                 .Concat(remoteIssues.Where(e => !e.AbsoluteIssueNumber.HasValue))
                                 .ToList();
        }

        private IEnumerable<Issue> OrderIssues(Newspaper newspaper, List<Issue> issues)
        {
            if (newspaper.NewspaperType == NewspaperTypes.Anime)
            {
                var withAbs = issues.Where(e => e.AbsoluteIssueNumber.HasValue)
                                      .OrderBy(e => e.AbsoluteIssueNumber);

                var withoutAbs = issues.Where(e => !e.AbsoluteIssueNumber.HasValue)
                                         .OrderBy(e => e.SeasonNumber)
                                         .ThenBy(e => e.IssueNumber);

                return withAbs.Concat(withoutAbs);
            }

            return issues.OrderBy(e => e.SeasonNumber).ThenBy(e => e.IssueNumber);
        }
    }
}
