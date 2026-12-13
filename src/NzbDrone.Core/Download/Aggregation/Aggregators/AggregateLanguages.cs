using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Download.Aggregation.Aggregators
{
    public class AggregateLanguages : IAggregateRemoteIssue
    {
        private readonly IIndexerFactory _indexerFactory;
        private readonly Logger _logger;

        public AggregateLanguages(IIndexerFactory indexerFactory,
                                  Logger logger)
        {
            _indexerFactory = indexerFactory;
            _logger = logger;
        }

        public RemoteIssue Aggregate(RemoteIssue remoteIssue)
        {
            var parsedIssueInfo = remoteIssue.ParsedIssueInfo;
            var releaseInfo = remoteIssue.Release;
            var languages = parsedIssueInfo.Languages;
            var newspaper = remoteIssue.Newspaper;
            var releaseTokens = parsedIssueInfo.ReleaseTokens ?? parsedIssueInfo.ReleaseTitle;
            var normalizedReleaseTokens = Parser.Parser.NormalizeIssueTitle(releaseTokens);
            var languagesToRemove = new List<Language>();

            if (newspaper == null)
            {
                _logger.Debug("Unable to aggregate languages, using parsed values: {0}", string.Join(", ", languages.ToList()));

                remoteIssue.Languages = releaseInfo != null && releaseInfo.Languages.Any() ? releaseInfo.Languages : languages;

                return remoteIssue;
            }

            if (releaseInfo != null && releaseInfo.Languages.Any())
            {
                _logger.Debug("Languages provided by indexer, using release values: {0}", string.Join(", ", releaseInfo.Languages));

                // Use languages from release (given by indexer or user) if available
                languages = releaseInfo.Languages;
            }
            else
            {
                // Exclude any languages that are part of the issue title, if the issue title is in the release tokens (falls back to release title)
                foreach (var issue in remoteIssue.Issues)
                {
                    var issueTitleLanguage = LanguageParser.ParseLanguages(issue.Title);

                    if (!issueTitleLanguage.Contains(Language.Unknown))
                    {
                        var normalizedIssueTitle = Parser.Parser.NormalizeIssueTitle(issue.Title);
                        var issueTitleIndex = normalizedReleaseTokens.IndexOf(normalizedIssueTitle,
                            StringComparison.CurrentCultureIgnoreCase);

                        if (issueTitleIndex >= 0)
                        {
                            releaseTokens = releaseTokens.Remove(issueTitleIndex, normalizedIssueTitle.Length);
                            languagesToRemove.AddRange(issueTitleLanguage);
                        }
                    }
                }

                // Remove any languages still in the title that would normally be removed
                languagesToRemove = languagesToRemove.Except(LanguageParser.ParseLanguages(releaseTokens)).ToList();

                // Remove all languages that aren't part of the updated releaseTokens
                languages = languages.Except(languagesToRemove).ToList();
            }

            if (releaseInfo?.Title?.IsNotNullOrWhiteSpace() == true)
            {
                IndexerDefinition indexer = null;

                if (releaseInfo is { IndexerId: > 0 })
                {
                    indexer = _indexerFactory.Find(releaseInfo.IndexerId);
                }

                if (indexer == null && releaseInfo.Indexer?.IsNotNullOrWhiteSpace() == true)
                {
                    indexer = _indexerFactory.FindByName(releaseInfo.Indexer);
                }

                if (indexer?.Settings is IIndexerSettings settings && settings.MultiLanguages.Any() && Parser.Parser.HasMultipleLanguages(releaseInfo.Title))
                {
                    // Use indexer setting for Multi-languages
                    if (languages.Count == 0 || (languages.Count == 1 && languages.First() == Language.Unknown))
                    {
                        languages = settings.MultiLanguages.Select(i => (Language)i).ToList();
                    }
                    else
                    {
                        languages.AddRange(settings.MultiLanguages.Select(i => (Language)i).Except(languages).ToList());
                    }
                }
            }

            // Use newspaper language as fallback if we couldn't parse a language
            if (languages.Count == 0 || (languages.Count == 1 && languages.First() == Language.Unknown))
            {
                languages = new List<Language> { newspaper.OriginalLanguage };
                _logger.Debug("Language couldn't be parsed from release, fallback to newspaper original language: {0}", newspaper.OriginalLanguage.Name);
            }

            if (languages.Contains(Language.Original))
            {
                languages.Remove(Language.Original);

                if (!languages.Contains(newspaper.OriginalLanguage))
                {
                    languages.Add(newspaper.OriginalLanguage);
                }
                else
                {
                    languages.Add(Language.Unknown);
                }
            }

            _logger.Debug("Selected languages: {0}", string.Join(", ", languages.ToList()));

            remoteIssue.Languages = languages;

            return remoteIssue;
        }
    }
}
