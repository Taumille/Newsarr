using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SameIssuesGrabSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly SameIssuesSpecification _sameIssuesSpecification;
        private readonly Logger _logger;

        public SameIssuesGrabSpecification(SameIssuesSpecification sameIssuesSpecification, Logger logger)
        {
            _sameIssuesSpecification = sameIssuesSpecification;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteIssue subject, ReleaseDecisionInformation information)
        {
            if (_sameIssuesSpecification.IsSatisfiedBy(subject.Issues))
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Issue file on disk contains more issues than this release contains");
            return DownloadSpecDecision.Reject(DownloadRejectionReason.ExistingFileHasMoreIssues, "Issue file on disk contains more issues than this release contains");
        }
    }
}
