using System;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Specifications
{
    public class IssueTitleSpecification : IImportDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly IBuildFileNames _buildFileNames;
        private readonly Logger _logger;

        public IssueTitleSpecification(IConfigService configService,
                                         IBuildFileNames buildFileNames,
                                         Logger logger)
        {
            _configService = configService;
            _buildFileNames = buildFileNames;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            if (localIssue.ExistingFile)
            {
                _logger.Debug("{0} is in newspaper folder, skipping check", localIssue.Path);
                return ImportSpecDecision.Accept();
            }

            var issueTitleRequired = _configService.IssueTitleRequired;

            if (issueTitleRequired == IssueTitleRequiredType.Never)
            {
                _logger.Debug("Issue titles are never required, skipping check");
                return ImportSpecDecision.Accept();
            }

            if (!_buildFileNames.RequiresIssueTitle(localIssue.Newspaper, localIssue.Issues))
            {
                _logger.Debug("File name format does not require issue title, skipping check");
                return ImportSpecDecision.Accept();
            }

            var issues = localIssue.Issues;

            foreach (var issue in issues)
            {
                var airDateUtc = issue.AirDateUtc;
                var title = issue.Title;

                if (airDateUtc.HasValue && airDateUtc.Value.Before(DateTime.UtcNow.AddHours(-48)))
                {
                    _logger.Debug("Issue aired more than 48 hours ago");
                    continue;
                }

                if (title.IsNullOrWhiteSpace())
                {
                    _logger.Debug("Issue does not have a title and recently aired");

                    return ImportSpecDecision.Reject(ImportRejectionReason.TitleMissing, "Issue does not have a title and recently aired");
                }

                if (title.Equals("TBA"))
                {
                    _logger.Debug("Issue has a TBA title and recently aired");

                    return ImportSpecDecision.Reject(ImportRejectionReason.TitleTba, "Issue has a TBA title and recently aired");
                }
            }

            return ImportSpecDecision.Accept();
        }
    }
}
