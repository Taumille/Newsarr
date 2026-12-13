using System;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.IssueImport.Specifications
{
    public class AbsoluteIssueNumberSpecification : IImportDecisionEngineSpecification
    {
        private readonly IBuildFileNames _buildFileNames;
        private readonly Logger _logger;

        public AbsoluteIssueNumberSpecification(IBuildFileNames buildFileNames, Logger logger)
        {
            _buildFileNames = buildFileNames;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            if (localIssue.Newspaper.NewspaperType != NewspaperTypes.Anime)
            {
                _logger.Debug("Newspaper type is not Anime, skipping check");
                return ImportSpecDecision.Accept();
            }

            if (!_buildFileNames.RequiresAbsoluteIssueNumber())
            {
                _logger.Debug("File name format does not require absolute issue number, skipping check");
                return ImportSpecDecision.Accept();
            }

            foreach (var issue in localIssue.Issues)
            {
                var airDateUtc = issue.AirDateUtc;
                var absoluteIssueNumber = issue.AbsoluteIssueNumber;

                if (airDateUtc.HasValue && airDateUtc.Value.Before(DateTime.UtcNow.AddDays(-1)))
                {
                    _logger.Debug("Issue aired more than 1 day ago");
                    continue;
                }

                if (!absoluteIssueNumber.HasValue)
                {
                    _logger.Debug("Issue does not have an absolute issue number and recently aired");

                    return ImportSpecDecision.Reject(ImportRejectionReason.MissingAbsoluteIssueNumber, "Issue does not have an absolute issue number and recently aired");
                }
            }

            return ImportSpecDecision.Accept();
        }
    }
}
