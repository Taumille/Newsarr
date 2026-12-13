using NLog;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class SeasonMatchSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SeasonMatchSpecification(Logger logger)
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

            var singleIssueSpec = information.SearchCriteria as SeasonSearchCriteria;

            if (singleIssueSpec == null)
            {
                return DownloadSpecDecision.Accept();
            }

            var seasonNumbers = remoteIssue.ParsedIssueInfo.SeasonNumbers;

            var matches = seasonNumbers.Count > 0
                ? seasonNumbers.Contains(singleIssueSpec.SeasonNumber)
                : singleIssueSpec.SeasonNumber == remoteIssue.MappedSeasonNumber;

            if (!matches)
            {
                _logger.Debug("Season number does not match searched season number, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongSeason, "Wrong season");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
