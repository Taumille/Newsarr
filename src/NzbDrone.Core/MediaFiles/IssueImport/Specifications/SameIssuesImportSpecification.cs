using NLog;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Specifications
{
    public class SameIssuesImportSpecification : IImportDecisionEngineSpecification
    {
        private readonly SameIssuesSpecification _sameIssuesSpecification;
        private readonly Logger _logger;

        public SameIssuesImportSpecification(SameIssuesSpecification sameIssuesSpecification, Logger logger)
        {
            _sameIssuesSpecification = sameIssuesSpecification;
            _logger = logger;
        }

        public RejectionType Type => RejectionType.Permanent;

        public ImportSpecDecision IsSatisfiedBy(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            if (_sameIssuesSpecification.IsSatisfiedBy(localIssue.Issues))
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("Issue file on disk contains more issues than this file contains");
            return ImportSpecDecision.Reject(ImportRejectionReason.ExistingFileHasMoreIssues, "Issue file on disk contains more issues than this file contains");
        }
    }
}
