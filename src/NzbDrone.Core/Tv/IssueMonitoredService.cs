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

            // Skip issue level monitoring when the newspaper was added from an import list
            if (monitoringOptions.Monitor == MonitorTypes.Skip)
            {
                return;
            }

            _logger.Debug("[{0}] Setting issue monitored status to {1}", newspaper.Title, monitoringOptions.Monitor);

            _issueService.SetIssueMonitoredByNewspaper(newspaper.Id, monitoringOptions.Monitor);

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
    }
}
