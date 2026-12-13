using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.DecisionEngine.Specifications.RssSync
{
    public class DeletedIssueFileSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public DeletedIssueFileSpecification(IDiskProvider diskProvider, IConfigService configService, Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Disk;
        public RejectionType Type => RejectionType.Temporary;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteIssue subject, ReleaseDecisionInformation information)
        {
            if (!_configService.AutoUnmonitorPreviouslyDownloadedIssues)
            {
                return DownloadSpecDecision.Accept();
            }

            if (information.SearchCriteria != null)
            {
                _logger.Debug("Skipping deleted issuefile check during search");
                return DownloadSpecDecision.Accept();
            }

            var missingIssueFiles = subject.Issues
                                             .Where(v => v.IssueFileId != 0)
                                             .Select(v => v.IssueFile.Value)
                                             .DistinctBy(v => v.Id)
                                             .Where(v => IsIssueFileMissing(subject.Newspaper, v))
                                             .ToArray();

            if (missingIssueFiles.Any())
            {
                foreach (var missingIssueFile in missingIssueFiles)
                {
                    _logger.Trace("Issue file {0} is missing from disk.", missingIssueFile.RelativePath);
                }

                _logger.Debug("Files for this issue exist in the database but not on disk, will be unmonitored on next diskscan. skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.IssueNotMonitored, "Issue is not monitored");
            }

            return DownloadSpecDecision.Accept();
        }

        private bool IsIssueFileMissing(Newspaper newspaper, IssueFile issueFile)
        {
            var fullPath = Path.Combine(newspaper.Path, issueFile.RelativePath);

            return !_diskProvider.FileExists(fullPath);
        }
    }
}
