using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.IssueImport.Specifications
{
    public class MatchesGrabSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MatchesGrabSpecification(Logger logger)
        {
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            if (localIssue.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            var releaseInfo = localIssue.Release;

            if (releaseInfo == null || releaseInfo.IssueIds.Empty())
            {
                return ImportSpecDecision.Accept();
            }

            var unexpected = localIssue.Issues.Where(e => releaseInfo.IssueIds.All(o => o != e.Id)).ToList();

            if (unexpected.Any())
            {
                _logger.Debug("Unexpected issue(s) in file: {0}", FormatIssue(unexpected));

                if (unexpected.Count == 1)
                {
                    return ImportSpecDecision.Reject(ImportRejectionReason.IssueNotFoundInRelease, "Issue {0} was not found in the grabbed release: {1}", FormatIssue(unexpected), releaseInfo.Title);
                }

                return ImportSpecDecision.Reject(ImportRejectionReason.IssueNotFoundInRelease, "Issues {0} were not found in the grabbed release: {1}", FormatIssue(unexpected), releaseInfo.Title);
            }

            return ImportSpecDecision.Accept();
        }

        private string FormatIssue(List<Issue> issues)
        {
            return string.Join(", ", issues.Select(e => $"{e.SeasonNumber}x{e.IssueNumber:00}"));
        }
    }
}
