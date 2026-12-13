using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class NewspaperSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public NewspaperSpecification(Logger logger)
        {
            _logger = logger;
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

            _logger.Debug("Checking if newspaper matches searched newspaper");

            if (remoteIssue.Newspaper.Id != searchCriteria.Newspaper.Id)
            {
                _logger.Debug("Newspaper {0} does not match {1}", remoteIssue.Newspaper, searchCriteria.Newspaper);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongNewspaper, "Wrong newspaper");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
