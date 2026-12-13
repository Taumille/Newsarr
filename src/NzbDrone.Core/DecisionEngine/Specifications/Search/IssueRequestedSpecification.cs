using System.Linq;
using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class IssueRequestedSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public IssueRequestedSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteIssue remoteIssue, ReleaseDecisionInformation information)
        {
            if (information.SearchCriteria == null)
            {
                return DownloadSpecDecision.Accept();
            }

            var criteriaIssues = information.SearchCriteria.Issues.Select(v => v.Id).ToList();
            var remoteIssues = remoteIssue.Issues.Select(v => v.Id).ToList();

            if (!criteriaIssues.Intersect(remoteIssues).Any())
            {
                _logger.Debug("Release rejected since the issue wasn't requested: {0}", remoteIssue.ParsedIssueInfo);

                if (remoteIssues.Any())
                {
                    var issues = remoteIssue.Issues.OrderBy(v => v.SeasonNumber).ThenBy(v => v.IssueNumber).ToList();

                    if (issues.Count > 1)
                    {
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongIssue, $"Issue wasn't requested: {issues.First().SeasonNumber}x{issues.First().IssueNumber}-{issues.Last().IssueNumber}");
                    }
                    else
                    {
                        return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongIssue, $"Issue wasn't requested: {issues.First().SeasonNumber}x{issues.First().IssueNumber}");
                    }
                }
                else
                {
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongIssue, "Issue wasn't requested");
                }
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
