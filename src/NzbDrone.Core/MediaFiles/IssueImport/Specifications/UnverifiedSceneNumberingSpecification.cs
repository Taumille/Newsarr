using System.Linq;
using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
namespace NzbDrone.Core.MediaFiles.IssueImport.Specifications
{
    public class UnverifiedSceneNumberingSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public UnverifiedSceneNumberingSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            if (localIssue.ExistingFile)
            {
                _logger.Debug("Skipping scene numbering check for existing issue");
                return ImportSpecDecision.Accept();
            }

            if (localIssue.Issues.Any(v => v.UnverifiedSceneNumbering))
            {
                _logger.Debug("This file uses unverified scene numbers, will not auto-import until numbering is confirmed on TheXEM. Skipping {0}", localIssue.Path);
                return ImportSpecDecision.Reject(ImportRejectionReason.UnverifiedSceneMapping, "This show has individual issue mappings on TheXEM but the mapping for this issue has not been confirmed yet by their administrators. TheXEM needs manual input.");
            }

            return ImportSpecDecision.Accept();
        }
    }
}
