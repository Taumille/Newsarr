using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Specifications
{
    public class FullSeasonSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public FullSeasonSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            if (localIssue.FileIssueInfo == null)
            {
                return ImportSpecDecision.Accept();
            }

            if (localIssue.FileIssueInfo.FullSeason)
            {
                _logger.Debug("Single issue file detected as containing all issues in the season due to no issue parsed from the file name.");
                return ImportSpecDecision.Reject(ImportRejectionReason.FullSeason, "Single issue file contains all issues in seasons. Review file name or manually import");
            }

            return ImportSpecDecision.Accept();
        }
    }
}
