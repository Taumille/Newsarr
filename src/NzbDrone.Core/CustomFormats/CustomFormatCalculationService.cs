using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.CustomFormats
{
    public interface ICustomFormatCalculationService
    {
        List<CustomFormat> ParseCustomFormat(RemoteIssue remoteIssue, long size);
        List<CustomFormat> ParseCustomFormat(IssueFile issueFile, Newspaper newspaper);
        List<CustomFormat> ParseCustomFormat(IssueFile issueFile);
        List<CustomFormat> ParseCustomFormat(Blocklist blocklist, Newspaper newspaper);
        List<CustomFormat> ParseCustomFormat(IssueHistory history, Newspaper newspaper);
        List<CustomFormat> ParseCustomFormat(LocalIssue localIssue, string fileName);
    }

    public class CustomFormatCalculationService : ICustomFormatCalculationService
    {
        private readonly ICustomFormatService _formatService;
        private readonly Logger _logger;

        public CustomFormatCalculationService(ICustomFormatService formatService, Logger logger)
        {
            _formatService = formatService;
            _logger = logger;
        }

        public List<CustomFormat> ParseCustomFormat(RemoteIssue remoteIssue, long size)
        {
            var input = new CustomFormatInput
            {
                IssueInfo = remoteIssue.ParsedIssueInfo,
                Newspaper = remoteIssue.Newspaper,
                Size = size,
                Languages = remoteIssue.Languages,
                IndexerFlags = remoteIssue.Release?.IndexerFlags ?? 0,
                ReleaseType = remoteIssue.ParsedIssueInfo.ReleaseType
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(IssueFile issueFile, Newspaper newspaper)
        {
            return ParseCustomFormat(issueFile, newspaper, _formatService.All());
        }

        public List<CustomFormat> ParseCustomFormat(IssueFile issueFile)
        {
            return ParseCustomFormat(issueFile, issueFile.Newspaper.Value, _formatService.All());
        }

        public List<CustomFormat> ParseCustomFormat(Blocklist blocklist, Newspaper newspaper)
        {
            var parsed = Parser.Parser.ParseTitle(blocklist.SourceTitle);

            var issueInfo = new ParsedIssueInfo
            {
                NewspaperTitle = newspaper.Title,
                ReleaseTitle = parsed?.ReleaseTitle ?? blocklist.SourceTitle,
                Quality = blocklist.Quality,
                Languages = blocklist.Languages,
                ReleaseGroup = parsed?.ReleaseGroup
            };

            var input = new CustomFormatInput
            {
                IssueInfo = issueInfo,
                Newspaper = newspaper,
                Size = blocklist.Size ?? 0,
                Languages = blocklist.Languages,
                IndexerFlags = blocklist.IndexerFlags,
                ReleaseType = blocklist.ReleaseType
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(IssueHistory history, Newspaper newspaper)
        {
            var parsed = Parser.Parser.ParseTitle(history.SourceTitle);

            long.TryParse(history.Data.GetValueOrDefault("size"), out var size);
            Enum.TryParse(history.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags indexerFlags);
            Enum.TryParse(history.Data.GetValueOrDefault("releaseType"), out ReleaseType releaseType);

            var issueInfo = new ParsedIssueInfo
            {
                NewspaperTitle = newspaper.Title,
                ReleaseTitle = parsed?.ReleaseTitle ?? history.SourceTitle,
                Quality = history.Quality,
                Languages = history.Languages,
                ReleaseGroup = parsed?.ReleaseGroup,
            };

            var input = new CustomFormatInput
            {
                IssueInfo = issueInfo,
                Newspaper = newspaper,
                Size = size,
                Languages = history.Languages,
                IndexerFlags = indexerFlags,
                ReleaseType = releaseType
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(LocalIssue localIssue, string fileName)
        {
            var issueInfo = new ParsedIssueInfo
            {
                NewspaperTitle = localIssue.Newspaper.Title,
                ReleaseTitle = localIssue.SceneName.IsNotNullOrWhiteSpace() ? localIssue.SceneName : Path.GetFileName(localIssue.Path),
                Quality = localIssue.Quality,
                Languages = localIssue.Languages,
                ReleaseGroup = localIssue.ReleaseGroup
            };

            var input = new CustomFormatInput
            {
                IssueInfo = issueInfo,
                Newspaper = localIssue.Newspaper,
                Size = localIssue.Size,
                Languages = localIssue.Languages,
                IndexerFlags = localIssue.IndexerFlags,
                ReleaseType = localIssue.ReleaseType,
                Filename = fileName
            };

            return ParseCustomFormat(input);
        }

        private List<CustomFormat> ParseCustomFormat(CustomFormatInput input)
        {
            return ParseCustomFormat(input, _formatService.All());
        }

        private static List<CustomFormat> ParseCustomFormat(CustomFormatInput input, List<CustomFormat> allCustomFormats)
        {
            var matches = new List<CustomFormat>();

            foreach (var customFormat in allCustomFormats)
            {
                var specificationMatches = customFormat.Specifications
                    .GroupBy(t => t.GetType())
                    .Select(g => new SpecificationMatchesGroup
                    {
                        Matches = g.ToDictionary(t => t, t => t.IsSatisfiedBy(input))
                    })
                    .ToList();

                if (specificationMatches.All(x => x.DidMatch))
                {
                    matches.Add(customFormat);
                }
            }

            return matches.OrderBy(x => x.Name).ToList();
        }

        private List<CustomFormat> ParseCustomFormat(IssueFile issueFile, Newspaper newspaper, List<CustomFormat> allCustomFormats)
        {
            var releaseTitle = string.Empty;

            if (issueFile.SceneName.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using scene name for release title: {0}", issueFile.SceneName);
                releaseTitle = issueFile.SceneName;
            }
            else if (issueFile.OriginalFilePath.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using original file path for release title: {0}", Path.GetFileName(issueFile.OriginalFilePath));
                releaseTitle = Path.GetFileName(issueFile.OriginalFilePath);
            }
            else if (issueFile.RelativePath.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using relative path for release title: {0}", Path.GetFileName(issueFile.RelativePath));
                releaseTitle = Path.GetFileName(issueFile.RelativePath);
            }

            var issueInfo = new ParsedIssueInfo
            {
                NewspaperTitle = newspaper.Title,
                ReleaseTitle = releaseTitle,
                Quality = issueFile.Quality,
                Languages = issueFile.Languages,
                ReleaseGroup = issueFile.ReleaseGroup,
            };

            var input = new CustomFormatInput
            {
                IssueInfo = issueInfo,
                Newspaper = newspaper,
                Size = issueFile.Size,
                Languages = issueFile.Languages,
                IndexerFlags = issueFile.IndexerFlags,
                ReleaseType = issueFile.ReleaseType,
                Filename = Path.GetFileName(issueFile.RelativePath),
            };

            return ParseCustomFormat(input, allCustomFormats);
        }
    }
}
