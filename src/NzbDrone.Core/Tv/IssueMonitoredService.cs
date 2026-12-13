using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Tv
{
    public interface IIssueMonitoredService
    {
        void SetIssueMonitoredStatus(Newspaper newspaper, MonitoringOptions monitoringOptions);
    }

    public class IssueMonitoredService : IIssueMonitoredService
    {
        private readonly INewspaperService _newspaperService;
        private readonly IIssueService _issueService;
        private readonly Logger _logger;

        public IssueMonitoredService(INewspaperService newspaperService, IIssueService issueService, Logger logger)
        {
            _newspaperService = newspaperService;
            _issueService = issueService;
            _logger = logger;
        }

        public void SetIssueMonitoredStatus(Newspaper newspaper, MonitoringOptions monitoringOptions)
        {
            // Update the newspaper without changing the issues
            if (monitoringOptions == null)
            {
                _newspaperService.UpdateNewspaper(newspaper, false);
                return;
            }

            // Fallback for v2 endpoints
            if (monitoringOptions.Monitor == MonitorTypes.Unknown)
            {
                LegacySetIssueMonitoredStatus(newspaper, monitoringOptions);
                return;
            }

            // Skip issue level monitoring and use season information when newspaper was added
            if (monitoringOptions.Monitor == MonitorTypes.Skip)
            {
                return;
            }

            var firstSeason = newspaper.Seasons.Select(s => s.SeasonNumber).Where(s => s > 0).MinOrDefault();
            var lastSeason = newspaper.Seasons.Select(s => s.SeasonNumber).MaxOrDefault();

            _logger.Debug("[{0}] Setting issue monitored status to {1}", newspaper.Title, monitoringOptions.Monitor);

            var monitoredSeasons = _issueService.SetIssueMonitoredByNewspaper(newspaper.Id, monitoringOptions.Monitor, firstSeason, lastSeason);

            foreach (var season in newspaper.Seasons)
            {
                var seasonNumber = season.SeasonNumber;

                // Monitor the last season when:
                // - Not specials
                // - The latest season
                // - Set to monitor all issues
                // - Set to monitor future issues and newspaper is continuing or not yet aired
                if (seasonNumber > 0 &&
                    seasonNumber == lastSeason &&
                    (monitoringOptions.Monitor == MonitorTypes.All ||
                     (monitoringOptions.Monitor == MonitorTypes.Future && newspaper.Status is NewspaperStatusType.Continuing or NewspaperStatusType.Upcoming)))
                {
                    season.Monitored = true;
                }
                else if (seasonNumber == firstSeason && monitoringOptions.Monitor == MonitorTypes.Pilot)
                {
                    // Don't monitor season 1 if only the pilot issue is monitored
                    season.Monitored = false;
                }
                else if (monitoredSeasons.Contains(seasonNumber))
                {
                    // Monitor the season if it has any monitor issues
                    season.Monitored = true;
                }

                // Don't monitor the season
                else
                {
                    season.Monitored = false;
                }
            }

            _newspaperService.UpdateNewspaper(newspaper, false);
        }

        private void LegacySetIssueMonitoredStatus(Newspaper newspaper, MonitoringOptions monitoringOptions)
        {
            _logger.Debug("[{0}] Setting issue monitored status.", newspaper.Title);

            var issues = _issueService.GetIssueByNewspaper(newspaper.Id);

            if (monitoringOptions.IgnoreIssuesWithFiles)
            {
                _logger.Debug("Unmonitoring Issues with Files");
                ToggleIssuesMonitoredState(issues.Where(e => e.HasFile), false);
            }
            else
            {
                _logger.Debug("Monitoring Issues with Files");
                ToggleIssuesMonitoredState(issues.Where(e => e.HasFile), true);
            }

            if (monitoringOptions.IgnoreIssuesWithoutFiles)
            {
                _logger.Debug("Unmonitoring Issues without Files");
                ToggleIssuesMonitoredState(issues.Where(e => !e.HasFile && e.AirDateUtc.HasValue && e.AirDateUtc.Value.Before(DateTime.UtcNow)), false);
            }
            else
            {
                _logger.Debug("Monitoring Issues without Files");
                ToggleIssuesMonitoredState(issues.Where(e => !e.HasFile && e.AirDateUtc.HasValue && e.AirDateUtc.Value.Before(DateTime.UtcNow)), true);
            }

            var lastSeason = newspaper.Seasons.Select(s => s.SeasonNumber).MaxOrDefault();

            foreach (var s in newspaper.Seasons)
            {
                var season = s;

                // If the season is unmonitored we should unmonitor all issues in that season

                if (!season.Monitored)
                {
                    _logger.Debug("Unmonitoring all issues in season {0}", season.SeasonNumber);
                    ToggleIssuesMonitoredState(issues.Where(e => e.SeasonNumber == season.SeasonNumber), false);
                }

                // If the season is not the latest season and all it's issues are unmonitored the season will be unmonitored

                if (season.SeasonNumber < lastSeason)
                {
                    if (issues.Where(e => e.SeasonNumber == season.SeasonNumber).All(e => !e.Monitored))
                    {
                        _logger.Debug("Unmonitoring season {0} because all issues are not monitored", season.SeasonNumber);
                        season.Monitored = false;
                    }
                }
            }

            _issueService.UpdateIssues(issues);

            _newspaperService.UpdateNewspaper(newspaper, false);
        }

        private void ToggleIssuesMonitoredState(IEnumerable<Issue> issues, bool monitored)
        {
            foreach (var issue in issues)
            {
                issue.Monitored = monitored;
            }
        }

        private void ToggleIssuesMonitoredState(List<Issue> issues, Func<Issue, bool> predicate)
        {
            ToggleIssuesMonitoredState(issues.Where(predicate), true);
            ToggleIssuesMonitoredState(issues.Where(e => !predicate(e)), false);
        }
    }
}
