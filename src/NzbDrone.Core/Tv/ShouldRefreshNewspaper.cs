using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Tv
{
    public interface ICheckIfNewspaperShouldBeRefreshed
    {
        bool ShouldRefresh(Newspaper newspaper);
    }

    public class ShouldRefreshNewspaper : ICheckIfNewspaperShouldBeRefreshed
    {
        private readonly IIssueService _issueService;
        private readonly Logger _logger;

        public ShouldRefreshNewspaper(IIssueService issueService, Logger logger)
        {
            _issueService = issueService;
            _logger = logger;
        }

        public bool ShouldRefresh(Newspaper newspaper)
        {
            try
            {
                if (newspaper.LastInfoSync < DateTime.UtcNow.AddDays(-30))
                {
                    _logger.Trace("Newspaper {0} last updated more than 30 days ago, should refresh.", newspaper.Title);
                    return true;
                }

                var issues = _issueService.GetIssueByNewspaper(newspaper.Id);

                var atLeastOneAiredIssueWithoutTitle = issues.Any(e =>
                    e.SeasonNumber > 0 &&
                    e.AirDateUtc.HasValue && e.AirDateUtc.Value.Before(DateTime.UtcNow) &&
                    e.Title.Equals("TBA", StringComparison.Ordinal));

                if (atLeastOneAiredIssueWithoutTitle)
                {
                    _logger.Trace("Newspaper {0} with at least one aired issue with TBA title, should refresh.",
                        newspaper.Title);
                    return true;
                }

                if (newspaper.LastInfoSync >= DateTime.UtcNow.AddHours(-6))
                {
                    _logger.Trace("Newspaper {0} last updated less than 6 hours ago, should not be refreshed.",
                        newspaper.Title);
                    return false;
                }

                if (newspaper.Status != NewspaperStatusType.Ended)
                {
                    _logger.Trace("Newspaper {0} is not ended, should refresh.", newspaper.Title);
                    return true;
                }

                var lastIssue = issues.MaxBy(e => e.AirDateUtc);

                if (lastIssue != null && lastIssue.AirDateUtc > DateTime.UtcNow.AddDays(-30))
                {
                    _logger.Trace("Last issue in {0} aired less than 30 days ago, should refresh.", newspaper.Title);
                    return true;
                }

                _logger.Trace("Newspaper {0} ended long ago, should not be refreshed.", newspaper.Title);
                return false;
            }
            catch (Exception e)
            {
                _logger.Error(e, "Unable to determine if newspaper should refresh, will try to refresh.");
                return true;
            }
        }
    }
}
