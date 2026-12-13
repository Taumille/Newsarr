using NLog;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SplitIssueSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SplitIssueSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteIssue subject, ReleaseDecisionInformation information)
        {
            if (subject.ParsedIssueInfo.IsSplitIssue)
            {
                _logger.Debug("Split issue release {0} rejected. Not supported", subject.Release.Title);
                return DownloadSpecDecision.Reject(DownloadRejectionReason.SplitIssue, "Split issue releases are not supported");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
