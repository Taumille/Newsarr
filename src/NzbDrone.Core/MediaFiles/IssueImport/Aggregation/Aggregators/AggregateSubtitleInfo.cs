using System;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Extras.Subtitles;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators
{
    public class AggregateSubtitleInfo : IAggregateLocalIssue
    {
        public int Order => 2;

        private readonly Logger _logger;

        public AggregateSubtitleInfo(Logger logger)
        {
            _logger = logger;
        }

        public LocalIssue Aggregate(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            var path = localIssue.Path;
            var isSubtitleFile = SubtitleFileExtensions.Extensions.Contains(Path.GetExtension(path));

            if (!isSubtitleFile)
            {
                return localIssue;
            }

            if (localIssue.Issues.Empty())
            {
                return localIssue;
            }

            var firstIssue = localIssue.Issues.First();
            var issueFile = firstIssue.IssueFile.Value;
            localIssue.SubtitleInfo = CleanSubtitleTitleInfo(issueFile, path, localIssue.FileNameBeforeRename);

            return localIssue;
        }

        public SubtitleTitleInfo CleanSubtitleTitleInfo(IssueFile issueFile, string path, string fileNameBeforeRename)
        {
            var subtitleTitleInfo = LanguageParser.ParseSubtitleLanguageInformation(path);

            var issueFileTitle = Path.GetFileNameWithoutExtension(fileNameBeforeRename ?? issueFile.RelativePath);
            var originalIssueFileTitle = Path.GetFileNameWithoutExtension(issueFile.OriginalFilePath) ?? string.Empty;

            if (subtitleTitleInfo.TitleFirst && (issueFileTitle.Contains(subtitleTitleInfo.RawTitle, StringComparison.OrdinalIgnoreCase) || originalIssueFileTitle.Contains(subtitleTitleInfo.RawTitle, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.Debug("Subtitle title '{0}' is in issue file title '{1}'. Removing from subtitle title.", subtitleTitleInfo.RawTitle, issueFileTitle);

                subtitleTitleInfo = LanguageParser.ParseBasicSubtitle(path);
            }

            var cleanedTags = subtitleTitleInfo.LanguageTags.Where(t => !issueFileTitle.Contains(t, StringComparison.OrdinalIgnoreCase)).ToList();

            if (cleanedTags.Count != subtitleTitleInfo.LanguageTags.Count)
            {
                _logger.Debug("Removed language tags '{0}' from subtitle title '{1}'.", string.Join(", ", subtitleTitleInfo.LanguageTags.Except(cleanedTags)), subtitleTitleInfo.RawTitle);
                subtitleTitleInfo.LanguageTags = cleanedTags;
            }

            return subtitleTitleInfo;
        }
    }
}
