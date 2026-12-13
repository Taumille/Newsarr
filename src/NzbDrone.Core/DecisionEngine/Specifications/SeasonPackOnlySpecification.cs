using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SeasonPackOnlySpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SeasonPackOnlySpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteIssue subject, ReleaseDecisionInformation information)
        {
            var searchCriteria = information.SearchCriteria;

            if (searchCriteria == null || searchCriteria.Issues.Count == 1)
            {
                return DownloadSpecDecision.Accept();
            }

            if (subject.Release.SeasonSearchMaximumSingleIssueAge > 0)
            {
                if (subject.Newspaper.NewspaperType == NewspaperTypes.Standard && !subject.ParsedIssueInfo.FullSeason && subject.Issues.Count >= 1)
                {
                    // test against issues of the same season in the current search, and make sure they have an air date
                    var subset = searchCriteria.Issues.Where(e => e.AirDateUtc.HasValue && e.SeasonNumber == subject.Issues.First().SeasonNumber).ToList();

                    if (subset.Count > 0 && subset.Max(e => e.AirDateUtc).Value.Before(DateTime.UtcNow - TimeSpan.FromDays(subject.Release.SeasonSearchMaximumSingleIssueAge)))
                    {
                        _logger.Debug("Release {0}: last issue in this season aired more than {1} days ago, season pack required.", subject.Release.Title, subject.Release.SeasonSearchMaximumSingleIssueAge);
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.NotSeasonPack, "Last issue in this season aired more than {0} days ago, season pack required.", subject.Release.SeasonSearchMaximumSingleIssueAge);
                    }
                }
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
