using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.IssueImport.Specifications
{
    public class MatchesFolderSpecification : IImportDecisionEngineSpecification
    {
        private readonly Logger _logger;
        private readonly IParsingService _parsingService;

        public MatchesFolderSpecification(IParsingService parsingService, Logger logger)
        {
            _logger = logger;
            _parsingService = parsingService;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            if (localIssue.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            var fileInfo = localIssue.FileIssueInfo;
            var folderInfo = localIssue.FolderIssueInfo;

            if (fileInfo != null && fileInfo.IsPossibleSceneSeasonSpecial)
            {
                fileInfo = _parsingService.ParseSpecialIssueTitle(fileInfo, fileInfo.ReleaseTitle, localIssue.Newspaper.TvdbId, 0, null, 0);
            }

            if (folderInfo != null && folderInfo.IsPossibleSceneSeasonSpecial)
            {
                folderInfo = _parsingService.ParseSpecialIssueTitle(folderInfo, folderInfo.ReleaseTitle, localIssue.Newspaper.TvdbId, 0, null, 0);
            }

            if (folderInfo == null)
            {
                _logger.Debug("No folder ParsedIssueInfo, skipping check");
                return ImportSpecDecision.Accept();
            }

            if (fileInfo == null)
            {
                _logger.Debug("No file ParsedIssueInfo, skipping check");
                return ImportSpecDecision.Accept();
            }

            var folderIssues = _parsingService.GetIssues(folderInfo, localIssue.Newspaper, true);
            var fileIssues = _parsingService.GetIssues(fileInfo, localIssue.Newspaper, true);

            if (folderIssues.Empty())
            {
                _logger.Debug("No issue numbers in folder ParsedIssueInfo, skipping check");
                return ImportSpecDecision.Accept();
            }

            var unexpected = fileIssues.Where(e => folderIssues.All(o => o.Id != e.Id)).ToList();

            if (unexpected.Any())
            {
                _logger.Debug("Unexpected issue(s) in file: {0}", FormatIssue(unexpected));

                if (unexpected.Count == 1)
                {
                    return ImportSpecDecision.Reject(ImportRejectionReason.IssueUnexpected, "Issue {0} was unexpected considering the {1} folder name", FormatIssue(unexpected), folderInfo.ReleaseTitle);
                }

                return ImportSpecDecision.Reject(ImportRejectionReason.IssueUnexpected, "Issues {0} were unexpected considering the {1} folder name", FormatIssue(unexpected), folderInfo.ReleaseTitle);
            }

            return ImportSpecDecision.Accept();
        }

        private string FormatIssue(List<Issue> issues)
        {
            return string.Join(", ", issues.Select(e => $"{e.SeasonNumber}x{e.IssueNumber:00}"));
        }
    }
}
