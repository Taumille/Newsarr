using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Specifications
{
    public class SplitIssueSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SplitIssueSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            if (localIssue.FileIssueInfo == null)
            {
                return ImportSpecDecision.Accept();
            }

            if (localIssue.FileIssueInfo.IsSplitIssue)
            {
                _logger.Debug("Single issue split into multiple files");
                return ImportSpecDecision.Reject(ImportRejectionReason.SplitIssue, "Single issue split into multiple files");
            }

            return ImportSpecDecision.Accept();
        }
    }
}
