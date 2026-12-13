using System.Collections.Generic;
using System.IO;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators
{
    public class AggregateIssues : IAggregateLocalIssue
    {
        public int Order => 1;

        private readonly IParsingService _parsingService;

        public AggregateIssues(IParsingService parsingService)
        {
            _parsingService = parsingService;
        }

        public LocalIssue Aggregate(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            localIssue.Issues = GetIssues(localIssue);

            return localIssue;
        }

        private ParsedIssueInfo GetBestIssueInfo(LocalIssue localIssue)
        {
            var parsedIssueInfo = localIssue.FileIssueInfo;
            var downloadClientIssueInfo = localIssue.DownloadClientIssueInfo;
            var folderIssueInfo = localIssue.FolderIssueInfo;

            if (!localIssue.OtherVideoFiles && !SceneChecker.IsSceneTitle(Path.GetFileNameWithoutExtension(localIssue.Path)))
            {
                if (downloadClientIssueInfo != null &&
                    !downloadClientIssueInfo.FullSeason &&
                    PreferOtherIssueInfo(parsedIssueInfo, downloadClientIssueInfo))
                {
                    parsedIssueInfo = localIssue.DownloadClientIssueInfo;
                }
                else if (folderIssueInfo != null &&
                         !folderIssueInfo.FullSeason &&
                         PreferOtherIssueInfo(parsedIssueInfo, folderIssueInfo))
                {
                    parsedIssueInfo = localIssue.FolderIssueInfo;
                }
            }

            if (parsedIssueInfo == null)
            {
                parsedIssueInfo = GetSpecialIssueInfo(localIssue, parsedIssueInfo);
            }

            return parsedIssueInfo;
        }

        private ParsedIssueInfo GetSpecialIssueInfo(LocalIssue localIssue, ParsedIssueInfo parsedIssueInfo)
        {
            var title = Path.GetFileNameWithoutExtension(localIssue.Path);
            var specialIssueInfo = _parsingService.ParseSpecialIssueTitle(parsedIssueInfo, title, localIssue.Newspaper);

            return specialIssueInfo;
        }

        private List<Issue> GetIssues(LocalIssue localIssue)
        {
            var bestIssueInfoForIssues = GetBestIssueInfo(localIssue);
            var isMediaFile = MediaFileExtensions.Extensions.Contains(Path.GetExtension(localIssue.Path));

            if (bestIssueInfoForIssues == null)
            {
                return new List<Issue>();
            }

            if (ValidateParsedIssueInfo.ValidateForNewspaperType(bestIssueInfoForIssues, localIssue.Newspaper, isMediaFile))
            {
                var issues = _parsingService.GetIssues(bestIssueInfoForIssues, localIssue.Newspaper, localIssue.SceneSource);

                if (issues.Empty() && bestIssueInfoForIssues.IsPossibleSpecialIssue)
                {
                    var parsedSpecialIssueInfo = GetSpecialIssueInfo(localIssue, bestIssueInfoForIssues);

                    if (parsedSpecialIssueInfo != null)
                    {
                        issues = _parsingService.GetIssues(parsedSpecialIssueInfo, localIssue.Newspaper, localIssue.SceneSource);
                    }
                }

                return issues;
            }

            return new List<Issue>();
        }

        private bool PreferOtherIssueInfo(ParsedIssueInfo fileIssueInfo, ParsedIssueInfo otherIssueInfo)
        {
            if (fileIssueInfo == null)
            {
                return true;
            }

            // When the files issue info is not absolute prefer it over a parsed issue info that is absolute
            if (!fileIssueInfo.IsAbsoluteNumbering && otherIssueInfo.IsAbsoluteNumbering)
            {
                return false;
            }

            return true;
        }
    }
}
