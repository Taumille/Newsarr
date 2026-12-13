using System.Linq;
using NLog;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class SingleIssueSearchMatchSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;
        private readonly ISceneMappingService _sceneMappingService;

        public SingleIssueSearchMatchSpecification(ISceneMappingService sceneMappingService, Logger logger)
        {
            _logger = logger;
            _sceneMappingService = sceneMappingService;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteIssue remoteIssue, ReleaseDecisionInformation information)
        {
            var searchCriteria = information.SearchCriteria;

            if (searchCriteria == null)
            {
                return DownloadSpecDecision.Accept();
            }

            if (searchCriteria is SingleIssueSearchCriteria singleIssueSpec)
            {
                return IsSatisfiedBy(remoteIssue, singleIssueSpec);
            }

            if (searchCriteria is AnimeIssueSearchCriteria animeIssueSpec)
            {
                return IsSatisfiedBy(remoteIssue, animeIssueSpec);
            }

            return DownloadSpecDecision.Accept();
        }

        private DownloadSpecDecision IsSatisfiedBy(RemoteIssue remoteIssue, SingleIssueSearchCriteria singleIssueSpec)
        {
            if (!remoteIssue.ParsedIssueInfo.IssueNumbers.Any())
            {
                _logger.Debug("Full season result during single issue search, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.FullSeason, "Full season pack");
            }

            if (!remoteIssue.ParsedIssueInfo.IssueNumbers.Contains(singleIssueSpec.IssueNumber))
            {
                _logger.Debug("Issue number does not match searched issue number, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongIssue, "Wrong issue");
            }

            return DownloadSpecDecision.Accept();
        }

        private DownloadSpecDecision IsSatisfiedBy(RemoteIssue remoteIssue, AnimeIssueSearchCriteria animeIssueSpec)
        {
            if (remoteIssue.ParsedIssueInfo.FullSeason)
            {
                _logger.Debug("Full season result during single issue search, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.FullSeason, "Full season pack");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
