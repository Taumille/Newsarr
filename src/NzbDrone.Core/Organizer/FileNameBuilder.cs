using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Organizer
{
    public interface IBuildFileNames
    {
        string BuildFileName(List<Issue> issues, Newspaper newspaper, IssueFile issueFile, string extension = "", NamingConfig namingConfig = null, List<CustomFormat> customFormats = null);
        string BuildFilePath(List<Issue> issues, Newspaper newspaper, IssueFile issueFile, string extension, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null);
        string BuildSeasonPath(Newspaper newspaper, int seasonNumber);
        string GetNewspaperFolder(Newspaper newspaper, NamingConfig namingConfig = null);
        string GetNewspaperFolder(Newspaper newspaper, string title, NamingConfig namingConfig = null);
        string GetSeasonFolder(Newspaper newspaper, int seasonNumber, NamingConfig namingConfig = null);
        bool RequiresIssueTitle(Newspaper newspaper, List<Issue> issues);
        bool RequiresAbsoluteIssueNumber();
    }

    public class FileNameBuilder : IBuildFileNames
    {
        private const string MediaInfoVideoDynamicRangeToken = "{MediaInfo VideoDynamicRange}";
        private const string MediaInfoVideoDynamicRangeTypeToken = "{MediaInfo VideoDynamicRangeType}";

        private readonly INamingConfigService _namingConfigService;
        private readonly IQualityDefinitionService _qualityDefinitionService;
        private readonly IUpdateMediaInfo _mediaInfoUpdater;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly ICached<IssueFormat[]> _issueFormatCache;
        private readonly ICached<AbsoluteIssueFormat[]> _absoluteIssueFormatCache;
        private readonly ICached<bool> _requiresIssueTitleCache;
        private readonly ICached<bool> _requiresAbsoluteIssueNumberCache;
        private readonly ICached<bool> _patternHasIssueIdentifierCache;
        private readonly Logger _logger;

        private static readonly Regex TitleRegex = new Regex(@"(?<escaped>\{\{|\}\})|\{(?<prefix>[- ._\[(]*)(?<token>(?:[a-z0-9]+)(?:(?<separator>[- ._]+)(?:[a-z0-9]+))?)(?::(?<customFormat>[ ,a-z0-9+-]+(?<![- ])))?(?<suffix>[- ._)\]]*)\}",
                                                             RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static readonly Regex IssueRegex = new Regex(@"(?<issue>\{issue(?:\:0+)?})",
                                                               RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex SeasonRegex = new Regex(@"(?<season>\{season(?:\:0+)?})",
                                                              RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex AbsoluteIssueRegex = new Regex(@"(?<absolute>\{absolute(?:\:0+)?})",
                                                               RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex SeasonIssuePatternRegex = new Regex(@"(?<separator>(?<=})[- ._]+?)?(?<seasonIssue>s?{season(?:\:0+)?}(?<issueSeparator>[- ._]?[ex])(?<issue>{issue(?:\:0+)?}))(?<separator>[- ._]+?(?={))?",
                                                                            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex AbsoluteIssuePatternRegex = new Regex(@"(?<separator>(?<=})[- ._]+?)?(?<absolute>{absolute(?:\:0+)?})(?<separator>[- ._]+?(?={))?",
                                                                    RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex AirDateRegex = new Regex(@"\{Air(\s|\W|_)Date\}", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex NewspaperTitleRegex = new Regex(@"(?<token>\{(?:Newspaper)(?<separator>[- ._])(Clean)?Title(The)?(Without)?(Year)?(?::(?<customFormat>[0-9-]+))?\})",
                                                                            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex FileNameCleanupRegex = new Regex(@"([- ._])(\1)+", RegexOptions.Compiled);
        private static readonly Regex TrimSeparatorsRegex = new Regex(@"[- ._]+$", RegexOptions.Compiled);

        private static readonly Regex ScenifyRemoveChars = new Regex(@"(?<=\s)(,|<|>|\/|\\|;|:|'|""|\||`|’|~|!|\?|@|$|%|^|\*|-|_|=){1}(?=\s)|('|`|’|:|\?|,)(?=(?:(?:s|m|t|ve|ll|d|re)\s)|\s|$)|(\(|\)|\[|\]|\{|\})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ScenifyReplaceChars = new Regex(@"[\/]", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // TODO: Support Written numbers (One, Two, etc) and Roman Numerals (I, II, III etc)
        private static readonly Regex MultiPartCleanupRegex = new Regex(@"(?:\:?\s?(?:\(\d+\)|(Part|Pt\.?)\s?\d+))$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly char[] IssueTitleTrimCharacters = new[] { ' ', '.', '?' };

        private static readonly Regex TitlePrefixRegex = new Regex(@"^(The|An|A) (.*?)((?: *\([^)]+\))*)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex YearRegex = new Regex(@"\(\d{4}\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex ReservedDeviceNamesRegex = new Regex(@"^(?:aux|com[1-9]|con|lpt[1-9]|nul|prn)\.", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // generated from https://www.loc.gov/standards/iso639-2/ISO-639-2_utf-8.txt
        public static readonly ImmutableDictionary<string, string> Iso639BTMap = new Dictionary<string, string>
        {
            { "alb", "sqi" },
            { "arm", "hye" },
            { "baq", "eus" },
            { "bur", "mya" },
            { "chi", "zho" },
            { "cze", "ces" },
            { "dut", "nld" },
            { "fre", "fra" },
            { "geo", "kat" },
            { "ger", "deu" },
            { "gre", "ell" },
            { "gsw", "deu" },
            { "ice", "isl" },
            { "mac", "mkd" },
            { "mao", "mri" },
            { "may", "msa" },
            { "per", "fas" },
            { "rum", "ron" },
            { "slo", "slk" },
            { "tib", "bod" },
            { "wel", "cym" }
        }.ToImmutableDictionary();

        public static readonly ImmutableArray<string> BadCharacters = ImmutableArray.Create("\\", "/", "<", ">", "?", "*", "|", "\"");
        public static readonly ImmutableArray<string> GoodCharacters = ImmutableArray.Create("+", "+", "", "", "!", "-", "", "");

        public FileNameBuilder(INamingConfigService namingConfigService,
                               IQualityDefinitionService qualityDefinitionService,
                               ICacheManager cacheManager,
                               IUpdateMediaInfo mediaInfoUpdater,
                               ICustomFormatCalculationService formatCalculator,
                               Logger logger)
        {
            _namingConfigService = namingConfigService;
            _qualityDefinitionService = qualityDefinitionService;
            _mediaInfoUpdater = mediaInfoUpdater;
            _formatCalculator = formatCalculator;
            _issueFormatCache = cacheManager.GetCache<IssueFormat[]>(GetType(), "issueFormat");
            _absoluteIssueFormatCache = cacheManager.GetCache<AbsoluteIssueFormat[]>(GetType(), "absoluteIssueFormat");
            _requiresIssueTitleCache = cacheManager.GetCache<bool>(GetType(), "requiresIssueTitle");
            _requiresAbsoluteIssueNumberCache = cacheManager.GetCache<bool>(GetType(), "requiresAbsoluteIssueNumber");
            _patternHasIssueIdentifierCache = cacheManager.GetCache<bool>(GetType(), "patternHasIssueIdentifier");
            _logger = logger;
        }

        private string BuildFileName(List<Issue> issues, Newspaper newspaper, IssueFile issueFile, string extension, int maxPath, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            if (!namingConfig.RenameIssues)
            {
                return GetOriginalTitle(issueFile, true) + extension;
            }

            if (namingConfig.StandardIssueFormat.IsNullOrWhiteSpace() && newspaper.NewspaperType == NewspaperTypes.Standard)
            {
                throw new NamingFormatException("Standard issue format cannot be empty");
            }

            if (namingConfig.DailyIssueFormat.IsNullOrWhiteSpace() && newspaper.NewspaperType == NewspaperTypes.Daily)
            {
                throw new NamingFormatException("Daily issue format cannot be empty");
            }

            if (namingConfig.AnimeIssueFormat.IsNullOrWhiteSpace() && newspaper.NewspaperType == NewspaperTypes.Anime)
            {
                throw new NamingFormatException("Anime issue format cannot be empty");
            }

            var pattern = namingConfig.StandardIssueFormat;

            issues = issues.OrderBy(e => e.SeasonNumber).ThenBy(e => e.IssueNumber).ToList();

            if (newspaper.NewspaperType == NewspaperTypes.Daily && issues.First().SeasonNumber > 0)
            {
                pattern = namingConfig.DailyIssueFormat;
            }

            if (newspaper.NewspaperType == NewspaperTypes.Anime &&
                (issues.All(e => e.AbsoluteIssueNumber.HasValue) ||
                !RequiresAbsoluteIssueNumber()))
            {
                pattern = namingConfig.AnimeIssueFormat;
            }

            var splitPatterns = pattern.Split(new char[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            var components = new List<string>();

            for (var i = 0; i < splitPatterns.Length; i++)
            {
                var splitPattern = splitPatterns[i];
                var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);
                var patternHasIssueIdentifier = GetPatternHasIssueIdentifier(splitPattern);

                splitPattern = AddSeasonIssueNumberingTokens(splitPattern, tokenHandlers, issues, namingConfig);
                splitPattern = AddAbsoluteNumberingTokens(splitPattern, tokenHandlers, newspaper, issues, namingConfig);
                splitPattern = splitPattern.Replace("...", "{{ellipsis}}");

                UpdateMediaInfoIfNeeded(splitPattern, issueFile, newspaper);

                AddNewspaperTokens(tokenHandlers, newspaper, newspaper.Title);
                AddIdTokens(tokenHandlers, newspaper);
                AddIssueTokens(tokenHandlers, issues);
                AddIssueTitlePlaceholderTokens(tokenHandlers);
                AddIssueFileTokens(tokenHandlers, issueFile, !patternHasIssueIdentifier || issueFile.Id == 0);
                AddQualityTokens(tokenHandlers, newspaper, issueFile);
                AddMediaInfoTokens(tokenHandlers, issueFile);
                AddCustomFormats(tokenHandlers, newspaper, issueFile, customFormats);

                var component = ReplaceTokens(splitPattern, tokenHandlers, namingConfig, true).Trim();
                var maxPathSegmentLength = Math.Min(LongPathSupport.MaxFileNameLength, maxPath);
                if (i == splitPatterns.Length - 1)
                {
                    maxPathSegmentLength -= extension.GetByteCount();
                }

                var maxIssueTitleLength = maxPathSegmentLength - GetLengthWithoutIssueTitle(component, namingConfig);

                AddIssueTitleTokens(tokenHandlers, issues, maxIssueTitleLength);
                component = ReplaceTokens(component, tokenHandlers, namingConfig).Trim();

                component = FileNameCleanupRegex.Replace(component, match => match.Captures[0].Value[0].ToString());
                component = TrimSeparatorsRegex.Replace(component, string.Empty);
                component = component.Replace("{ellipsis}", "...");
                component = ReplaceReservedDeviceNames(component);

                components.Add(component);
            }

            return string.Join(Path.DirectorySeparatorChar.ToString(), components) + extension;
        }

        public string BuildFileName(List<Issue> issues, Newspaper newspaper, IssueFile issueFile, string extension = "", NamingConfig namingConfig = null, List<CustomFormat> customFormats = null)
        {
            return BuildFileName(issues, newspaper, issueFile, extension, LongPathSupport.MaxFilePathLength, namingConfig, customFormats);
        }

        public string BuildFilePath(List<Issue> issues, Newspaper newspaper, IssueFile issueFile, string extension, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null)
        {
            Ensure.That(extension, () => extension).IsNotNullOrWhiteSpace();

            var seasonPath = BuildSeasonPath(newspaper, issues.First().SeasonNumber);
            var remainingPathLength = LongPathSupport.MaxFilePathLength - seasonPath.GetByteCount() - 1;
            var fileName = BuildFileName(issues, newspaper, issueFile, extension, remainingPathLength, namingConfig, customFormats);

            return Path.Combine(seasonPath, fileName);
        }

        public string BuildSeasonPath(Newspaper newspaper, int seasonNumber)
        {
            var path = newspaper.Path;

            if (newspaper.SeasonFolder)
            {
                var seasonFolder = GetSeasonFolder(newspaper, seasonNumber);

                seasonFolder = CleanFileName(seasonFolder);

                path = Path.Combine(path, seasonFolder);
            }

            return path;
        }

        public string GetNewspaperFolder(Newspaper newspaper, NamingConfig namingConfig = null)
        {
            return GetNewspaperFolder(newspaper, newspaper.Title, namingConfig);
        }

        public string GetNewspaperFolder(Newspaper newspaper, string title, NamingConfig namingConfig = null)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);

            AddNewspaperTokens(tokenHandlers, newspaper, title);
            AddIdTokens(tokenHandlers, newspaper);

            var folderName = ReplaceTokens(namingConfig.NewspaperFolderFormat, tokenHandlers, namingConfig);

            folderName = CleanFolderName(folderName);
            folderName = ReplaceReservedDeviceNames(folderName);
            folderName = folderName.Replace("{ellipsis}", "...");

            return folderName;
        }

        public string GetSeasonFolder(Newspaper newspaper, int seasonNumber, NamingConfig namingConfig = null)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            var title = newspaper.Seasons.FirstOrDefault(s => s.SeasonNumber == seasonNumber)?.Title;
            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);

            AddNewspaperTokens(tokenHandlers, newspaper, newspaper.Title);
            AddIdTokens(tokenHandlers, newspaper);
            AddSeasonNumberToken(tokenHandlers, seasonNumber);
            AddSeasonTitleToken(tokenHandlers, title);

            var format = seasonNumber == 0 ? namingConfig.SpecialsFolderFormat : namingConfig.SeasonFolderFormat;
            var folderName = ReplaceTokens(format, tokenHandlers, namingConfig);

            folderName = CleanFolderName(folderName).Trim(' ', '.', '-', '_');
            folderName = ReplaceReservedDeviceNames(folderName);
            folderName = folderName.Replace("{ellipsis}", "...");

            return folderName;
        }

        public static string CleanTitle(string title)
        {
            title = title.Replace("&", "and");
            title = ScenifyReplaceChars.Replace(title, " ");
            title = ScenifyRemoveChars.Replace(title, string.Empty);

            return title.RemoveDiacritics();
        }

        public static string TitleThe(string title)
        {
            return TitlePrefixRegex.Replace(title, "$2, $1$3");
        }

        public static string CleanTitleThe(string title)
        {
            if (TitlePrefixRegex.IsMatch(title))
            {
                var splitResult = TitlePrefixRegex.Split(title);
                return $"{CleanTitle(splitResult[2]).Trim()}, {splitResult[1]}{CleanTitle(splitResult[3])}";
            }

            return CleanTitle(title);
        }

        public static string TitleYear(string title, int year)
        {
            // Don't use 0 for the year.
            if (year == 0)
            {
                return title;
            }

            // Regex match in case the year in the title doesn't match the year, for whatever reason.
            if (YearRegex.IsMatch(title))
            {
                return title;
            }

            return $"{title} ({year})";
        }

        public static string CleanTitleTheYear(string title, int year)
        {
            // Don't use 0 for the year.
            if (year == 0)
            {
                return CleanTitleThe(title);
            }

            // Regex match in case the year in the title doesn't match the year, for whatever reason.
            if (YearRegex.IsMatch(title))
            {
                var splitReturn = YearRegex.Split(title);
                var yearMatch = YearRegex.Match(title);
                return $"{CleanTitleThe(splitReturn[0].Trim())} {yearMatch.Value[1..5]}";
            }

            return $"{CleanTitleThe(title)} {year}";
        }

        public static string TitleWithoutYear(string title)
        {
            title = YearRegex.Replace(title, "");

            return title;
        }

        public static string TitleFirstCharacter(string title)
        {
            if (char.IsLetterOrDigit(title[0]))
            {
                return title.Substring(0, 1).ToUpper().RemoveDiacritics()[0].ToString();
            }

            // Try the second character if the first was non alphanumeric
            if (char.IsLetterOrDigit(title[1]))
            {
                return title.Substring(1, 1).ToUpper().RemoveDiacritics()[0].ToString();
            }

            // Default to "_" if no alphanumeric character can be found in the first 2 positions
            return "_";
        }

        public static string CleanFileName(string name)
        {
            return CleanFileName(name, NamingConfig.Default);
        }

        public static string CleanFolderName(string name)
        {
            name = FileNameCleanupRegex.Replace(name, match => match.Captures[0].Value[0].ToString());

            return name.Trim(' ', '.');
        }

        public bool RequiresIssueTitle(Newspaper newspaper, List<Issue> issues)
        {
            var namingConfig = _namingConfigService.GetConfig();
            var pattern = namingConfig.StandardIssueFormat;

            if (!namingConfig.RenameIssues)
            {
                return false;
            }

            if (newspaper.NewspaperType == NewspaperTypes.Daily)
            {
                pattern = namingConfig.DailyIssueFormat;
            }

            if (newspaper.NewspaperType == NewspaperTypes.Anime && issues.All(e => e.AbsoluteIssueNumber.HasValue))
            {
                pattern = namingConfig.AnimeIssueFormat;
            }

            return _requiresIssueTitleCache.Get(pattern, () =>
            {
                var matches = TitleRegex.Matches(pattern);

                foreach (Match match in matches)
                {
                    var token = match.Groups["token"].Value;

                    if (FileNameBuilderTokenEqualityComparer.Instance.Equals(token, "{Issue Title}") ||
                        FileNameBuilderTokenEqualityComparer.Instance.Equals(token, "{Issue CleanTitle}"))
                    {
                        return true;
                    }
                }

                return false;
            });
        }

        public bool RequiresAbsoluteIssueNumber()
        {
            var namingConfig = _namingConfigService.GetConfig();
            var pattern = namingConfig.AnimeIssueFormat;

            return _requiresAbsoluteIssueNumberCache.Get(pattern, () =>
            {
                var matches = AbsoluteIssueRegex.Matches(pattern);

                return matches.Count > 0;
            });
        }

        private void AddNewspaperTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Newspaper newspaper, string title)
        {
            tokenHandlers["{Newspaper Title}"] = m => Truncate(title, m.CustomFormat);
            tokenHandlers["{Newspaper CleanTitle}"] = m => Truncate(CleanTitle(title), m.CustomFormat);
            tokenHandlers["{Newspaper TitleYear}"] = m => Truncate(TitleYear(title, newspaper.Year), m.CustomFormat);
            tokenHandlers["{Newspaper CleanTitleYear}"] = m => Truncate(CleanTitle(TitleYear(title, newspaper.Year)), m.CustomFormat);
            tokenHandlers["{Newspaper TitleWithoutYear}"] = m => Truncate(TitleWithoutYear(title), m.CustomFormat);
            tokenHandlers["{Newspaper CleanTitleWithoutYear}"] = m => Truncate(CleanTitle(TitleWithoutYear(title)), m.CustomFormat);
            tokenHandlers["{Newspaper TitleThe}"] = m => Truncate(TitleThe(title), m.CustomFormat);
            tokenHandlers["{Newspaper CleanTitleThe}"] = m => Truncate(CleanTitleThe(title), m.CustomFormat);
            tokenHandlers["{Newspaper TitleTheYear}"] = m => Truncate(TitleYear(TitleThe(title), newspaper.Year), m.CustomFormat);
            tokenHandlers["{Newspaper CleanTitleTheYear}"] = m => Truncate(CleanTitleTheYear(title, newspaper.Year), m.CustomFormat);
            tokenHandlers["{Newspaper TitleTheWithoutYear}"] = m => Truncate(TitleWithoutYear(TitleThe(title)), m.CustomFormat);
            tokenHandlers["{Newspaper CleanTitleTheWithoutYear}"] = m => Truncate(CleanTitleThe(TitleWithoutYear(title)), m.CustomFormat);
            tokenHandlers["{Newspaper TitleFirstCharacter}"] = m => Truncate(TitleFirstCharacter(TitleThe(title)), m.CustomFormat);
            tokenHandlers["{Newspaper Year}"] = m => newspaper.Year.ToString();
        }

        private string AddSeasonIssueNumberingTokens(string pattern, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, List<Issue> issues, NamingConfig namingConfig)
        {
            var issueFormats = GetIssueFormat(pattern).DistinctBy(v => v.SeasonIssuePattern).ToList();

            var index = 1;
            foreach (var issueFormat in issueFormats)
            {
                var seasonIssuePattern = issueFormat.SeasonIssuePattern;
                string formatPattern;

                switch ((MultiIssueStyle)namingConfig.MultiIssueStyle)
                {
                    case MultiIssueStyle.Duplicate:
                        formatPattern = issueFormat.Separator + issueFormat.SeasonIssuePattern;
                        seasonIssuePattern = FormatNumberTokens(seasonIssuePattern, formatPattern, issues);
                        break;

                    case MultiIssueStyle.Repeat:
                        formatPattern = issueFormat.IssueSeparator + issueFormat.IssuePattern;
                        seasonIssuePattern = FormatNumberTokens(seasonIssuePattern, formatPattern, issues);
                        break;

                    case MultiIssueStyle.Scene:
                        formatPattern = "-" + issueFormat.IssueSeparator + issueFormat.IssuePattern;
                        seasonIssuePattern = FormatNumberTokens(seasonIssuePattern, formatPattern, issues);
                        break;

                    case MultiIssueStyle.Range:
                        formatPattern = "-" + issueFormat.IssuePattern;
                        seasonIssuePattern = FormatRangeNumberTokens(seasonIssuePattern, formatPattern, issues);
                        break;

                    case MultiIssueStyle.PrefixedRange:
                        formatPattern = "-" + issueFormat.IssueSeparator + issueFormat.IssuePattern;
                        seasonIssuePattern = FormatRangeNumberTokens(seasonIssuePattern, formatPattern, issues);
                        break;

                    // MultiIssueStyle.Extend
                    default:
                        formatPattern = "-" + issueFormat.IssuePattern;
                        seasonIssuePattern = FormatNumberTokens(seasonIssuePattern, formatPattern, issues);
                        break;
                }

                var token = string.Format("{{Season Issue{0}}}", index++);
                pattern = pattern.Replace(issueFormat.SeasonIssuePattern, token);
                tokenHandlers[token] = m => seasonIssuePattern;
            }

            AddSeasonNumberToken(tokenHandlers, issues.First().SeasonNumber);

            if (issues.Count > 1)
            {
                tokenHandlers["{Issue}"] = m => issues.First().IssueNumber.ToString(m.CustomFormat) + "-" + issues.Last().IssueNumber.ToString(m.CustomFormat);
            }
            else
            {
                tokenHandlers["{Issue}"] = m => issues.First().IssueNumber.ToString(m.CustomFormat);
            }

            return pattern;
        }

        private string AddAbsoluteNumberingTokens(string pattern, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Newspaper newspaper, List<Issue> issues, NamingConfig namingConfig)
        {
            var absoluteIssueFormats = GetAbsoluteFormat(pattern).DistinctBy(v => v.AbsoluteIssuePattern).ToList();

            var index = 1;
            foreach (var absoluteIssueFormat in absoluteIssueFormats)
            {
                if (newspaper.NewspaperType != NewspaperTypes.Anime || issues.Any(e => !e.AbsoluteIssueNumber.HasValue))
                {
                    pattern = pattern.Replace(absoluteIssueFormat.AbsoluteIssuePattern, "");
                    continue;
                }

                var absoluteIssuePattern = absoluteIssueFormat.AbsoluteIssuePattern;
                string formatPattern;

                switch ((MultiIssueStyle)namingConfig.MultiIssueStyle)
                {
                    case MultiIssueStyle.Duplicate:
                        formatPattern = absoluteIssueFormat.Separator + absoluteIssueFormat.AbsoluteIssuePattern;
                        absoluteIssuePattern = FormatAbsoluteNumberTokens(absoluteIssuePattern, formatPattern, issues);
                        break;

                    case MultiIssueStyle.Repeat:
                        var repeatSeparator = absoluteIssueFormat.Separator.Trim().IsNullOrWhiteSpace() ? " " : absoluteIssueFormat.Separator.Trim();

                        formatPattern = repeatSeparator + absoluteIssueFormat.AbsoluteIssuePattern;
                        absoluteIssuePattern = FormatAbsoluteNumberTokens(absoluteIssuePattern, formatPattern, issues);
                        break;

                    case MultiIssueStyle.Scene:
                        formatPattern = "-" + absoluteIssueFormat.AbsoluteIssuePattern;
                        absoluteIssuePattern = FormatAbsoluteNumberTokens(absoluteIssuePattern, formatPattern, issues);
                        break;

                    case MultiIssueStyle.Range:
                    case MultiIssueStyle.PrefixedRange:
                        formatPattern = "-" + absoluteIssueFormat.AbsoluteIssuePattern;
                        var eps = new List<Issue> { issues.First() };

                        if (issues.Count > 1)
                        {
                            eps.Add(issues.Last());
                        }

                        absoluteIssuePattern = FormatAbsoluteNumberTokens(absoluteIssuePattern, formatPattern, eps);
                        break;

                        // MultiIssueStyle.Extend
                    default:
                        formatPattern = "-" + absoluteIssueFormat.AbsoluteIssuePattern;
                        absoluteIssuePattern = FormatAbsoluteNumberTokens(absoluteIssuePattern, formatPattern, issues);
                        break;
                }

                var token = string.Format("{{Absolute Pattern{0}}}", index++);
                pattern = pattern.Replace(absoluteIssueFormat.AbsoluteIssuePattern, token);
                tokenHandlers[token] = m => absoluteIssuePattern;
            }

            return pattern;
        }

        private void AddSeasonNumberToken(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, int seasonNumber)
        {
            tokenHandlers["{Season}"] = m => seasonNumber.ToString(m.CustomFormat);
        }

        private void AddSeasonTitleToken(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, string title)
        {
            tokenHandlers["{Season Title}"] = m => title.IsNullOrWhiteSpace() ? string.Empty : Truncate(title, m.CustomFormat);
            tokenHandlers["{Season CleanTitle}"] = m => title.IsNullOrWhiteSpace() ? string.Empty : Truncate(CleanTitle(title), m.CustomFormat);
        }

        private void AddIssueTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, List<Issue> issues)
        {
            if (!issues.First().AirDate.IsNullOrWhiteSpace())
            {
                tokenHandlers["{Air Date}"] = m => issues.First().AirDate.Replace('-', ' ');
            }
            else
            {
                tokenHandlers["{Air Date}"] = m => "Unknown";
            }
        }

        private void AddIssueTitlePlaceholderTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers)
        {
            tokenHandlers["{Issue Title}"] = m => null;
            tokenHandlers["{Issue CleanTitle}"] = m => null;
        }

        private void AddIssueTitleTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, List<Issue> issues, int maxLength)
        {
            tokenHandlers["{Issue Title}"] = m => GetIssueTitle(GetIssueTitles(issues), "+", maxLength, m.CustomFormat);
            tokenHandlers["{Issue CleanTitle}"] = m => GetIssueTitle(GetIssueTitles(issues).Select(CleanTitle).ToList(), "and", maxLength, m.CustomFormat);
        }

        private void AddIssueFileTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, IssueFile issueFile, bool useCurrentFilenameAsFallback)
        {
            tokenHandlers["{Original Title}"] = m => GetOriginalTitle(issueFile, useCurrentFilenameAsFallback);
            tokenHandlers["{Original Filename}"] = m => GetOriginalFileName(issueFile, useCurrentFilenameAsFallback);
            tokenHandlers["{Release Group}"] = m => issueFile.ReleaseGroup.IsNullOrWhiteSpace() ? m.DefaultValue("Newsarr") : Truncate(issueFile.ReleaseGroup, m.CustomFormat);
            tokenHandlers["{Release Hash}"] = m => issueFile.ReleaseHash ?? string.Empty;
        }

        private void AddQualityTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Newspaper newspaper, IssueFile issueFile)
        {
            var qualityTitle = _qualityDefinitionService.Get(issueFile.Quality.Quality).Title;
            var qualityProper = GetQualityProper(newspaper, issueFile.Quality);
            var qualityReal = GetQualityReal(newspaper, issueFile.Quality);

            tokenHandlers["{Quality Full}"] = m => string.Format("{0} {1} {2}", qualityTitle, qualityProper, qualityReal);
            tokenHandlers["{Quality Title}"] = m => qualityTitle;
            tokenHandlers["{Quality Proper}"] = m => qualityProper;
            tokenHandlers["{Quality Real}"] = m => qualityReal;
        }

        private static readonly IReadOnlyDictionary<string, int> MinimumMediaInfoSchemaRevisions =
            new Dictionary<string, int>(FileNameBuilderTokenEqualityComparer.Instance)
        {
            { MediaInfoVideoDynamicRangeToken, 5 },
            { MediaInfoVideoDynamicRangeTypeToken, 11 }
        };

        private void AddMediaInfoTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, IssueFile issueFile)
        {
            if (issueFile.MediaInfo == null)
            {
                _logger.Trace("Media info is unavailable for {0}", issueFile);

                return;
            }

            var sceneName = issueFile.GetSceneOrFileName();

            var videoCodec = MediaInfoFormatter.FormatVideoCodec(issueFile.MediaInfo, sceneName);
            var audioCodec = MediaInfoFormatter.FormatAudioCodec(issueFile.MediaInfo.PrimaryAudioStream, sceneName);
            var audioChannels = MediaInfoFormatter.FormatAudioChannels(issueFile.MediaInfo.PrimaryAudioStream);
            var audioLanguages = issueFile.MediaInfo.AudioStreams?.Select(l => l.Language).ToList() ?? [];
            var subtitles = issueFile.MediaInfo.SubtitleStreams?.Select(l => l.Language).ToList() ?? [];

            var videoBitDepth = issueFile.MediaInfo.VideoBitDepth > 0 ? issueFile.MediaInfo.VideoBitDepth.ToString() : 8.ToString();
            var audioChannelsFormatted = audioChannels > 0 ?
                                audioChannels.ToString("F1", CultureInfo.InvariantCulture) :
                                string.Empty;

            tokenHandlers["{MediaInfo Video}"] = m => videoCodec;
            tokenHandlers["{MediaInfo VideoCodec}"] = m => videoCodec;
            tokenHandlers["{MediaInfo VideoBitDepth}"] = m => videoBitDepth;

            tokenHandlers["{MediaInfo Audio}"] = m => audioCodec;
            tokenHandlers["{MediaInfo AudioCodec}"] = m => audioCodec;
            tokenHandlers["{MediaInfo AudioChannels}"] = m => audioChannelsFormatted;
            tokenHandlers["{MediaInfo AudioLanguages}"] = m => GetLanguagesToken(audioLanguages, m.CustomFormat, true, true);
            tokenHandlers["{MediaInfo AudioLanguagesAll}"] = m => GetLanguagesToken(audioLanguages, m.CustomFormat, false, true);

            tokenHandlers["{MediaInfo SubtitleLanguages}"] = m => GetLanguagesToken(subtitles, m.CustomFormat, false, true);
            tokenHandlers["{MediaInfo SubtitleLanguagesAll}"] = m => GetLanguagesToken(subtitles, m.CustomFormat, false, true);

            tokenHandlers["{MediaInfo Simple}"] = m => $"{videoCodec} {audioCodec}";

            tokenHandlers["{MediaInfo Full}"] = m => $"{videoCodec} {audioCodec}{GetLanguagesToken(audioLanguages, m.CustomFormat, true, true)} {GetLanguagesToken(subtitles, m.CustomFormat, false, true)}";

            tokenHandlers[MediaInfoVideoDynamicRangeToken] =
                m => MediaInfoFormatter.FormatVideoDynamicRange(issueFile.MediaInfo);
            tokenHandlers[MediaInfoVideoDynamicRangeTypeToken] =
                m => MediaInfoFormatter.FormatVideoDynamicRangeType(issueFile.MediaInfo);
        }

        private void AddCustomFormats(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Newspaper newspaper, IssueFile issueFile, List<CustomFormat> customFormats = null)
        {
            if (customFormats == null)
            {
                issueFile.Newspaper = newspaper;
                customFormats = _formatCalculator.ParseCustomFormat(issueFile, newspaper);
            }

            tokenHandlers["{Custom Formats}"] = m => GetCustomFormatsToken(customFormats, m.CustomFormat);
            tokenHandlers["{Custom Format}"] = m =>
            {
                if (m.CustomFormat.IsNullOrWhiteSpace())
                {
                    return string.Empty;
                }

                return customFormats.FirstOrDefault(x => x.IncludeCustomFormatWhenRenaming && x.Name == m.CustomFormat)?.ToString() ?? string.Empty;
            };
        }

        private void AddIdTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Newspaper newspaper)
        {
            tokenHandlers["{ImdbId}"] = m => newspaper.ImdbId ?? string.Empty;
            tokenHandlers["{TvdbId}"] = m => newspaper.TvdbId.ToString();
            tokenHandlers["{TvMazeId}"] = m => newspaper.TvMazeId > 0 ? newspaper.TvMazeId.ToString() : string.Empty;
            tokenHandlers["{TmdbId}"] = m => newspaper.TmdbId > 0 ? newspaper.TmdbId.ToString() : string.Empty;
        }

        private string GetCustomFormatsToken(List<CustomFormat> customFormats, string filter)
        {
            var tokens = customFormats.Where(x => x.IncludeCustomFormatWhenRenaming).ToList();

            var filteredTokens = tokens;

            if (filter.IsNotNullOrWhiteSpace())
            {
                if (filter.StartsWith("-"))
                {
                    var splitFilter = filter.Substring(1).Split(',');
                    filteredTokens = tokens.Where(c => !splitFilter.Contains(c.Name)).ToList();
                }
                else
                {
                    var splitFilter = filter.Split(',');
                    filteredTokens = tokens.Where(c => splitFilter.Contains(c.Name)).ToList();
                }
            }

            return string.Join(" ", filteredTokens);
        }

        private string GetLanguagesToken(List<string> mediaInfoLanguages, string filter, bool skipEnglishOnly, bool quoted)
        {
            var tokens = new List<string>();
            foreach (var item in mediaInfoLanguages)
            {
                if (!string.IsNullOrWhiteSpace(item) && item != "und")
                {
                    tokens.Add(item.Trim());
                }
            }

            for (var i = 0; i < tokens.Count; i++)
            {
                try
                {
                    var token = tokens[i].ToLowerInvariant();
                    if (Iso639BTMap.TryGetValue(token, out var mapped))
                    {
                        token = mapped;
                    }

                    var cultureInfo = new CultureInfo(token);
                    tokens[i] = cultureInfo.TwoLetterISOLanguageName.ToUpper();
                }
                catch
                {
                }
            }

            tokens = tokens.Distinct().ToList();

            var filteredTokens = tokens;

            // Exclude or filter
            if (filter.IsNotNullOrWhiteSpace())
            {
                if (filter.StartsWith("-"))
                {
                    filteredTokens = tokens.Except(filter.Split('-')).ToList();
                }
                else
                {
                    filteredTokens = filter.Split('+').Intersect(tokens).ToList();
                }
            }

            // Replace with wildcard (maybe too limited)
            if (filter.IsNotNullOrWhiteSpace() && filter.EndsWith("+") && filteredTokens.Count != tokens.Count)
            {
                filteredTokens.Add("--");
            }

            if (skipEnglishOnly && filteredTokens.Count == 1 && filteredTokens.First() == "EN")
            {
                return string.Empty;
            }

            var response = string.Join("+", filteredTokens);

            if (quoted && response.IsNotNullOrWhiteSpace())
            {
                return $"[{response}]";
            }
            else
            {
                return response;
            }
        }

        private void UpdateMediaInfoIfNeeded(string pattern, IssueFile issueFile, Newspaper newspaper)
        {
            if (newspaper.Path.IsNullOrWhiteSpace())
            {
                return;
            }

            var schemaRevision = issueFile.MediaInfo != null ? issueFile.MediaInfo.SchemaRevision : 0;
            var matches = TitleRegex.Matches(pattern);

            var shouldUpdateMediaInfo = matches.Cast<Match>()
                .Select(m => MinimumMediaInfoSchemaRevisions.GetValueOrDefault(m.Value, -1))
                .Any(r => schemaRevision < r);

            if (shouldUpdateMediaInfo)
            {
                _mediaInfoUpdater.Update(issueFile, newspaper);
            }
        }

        private string ReplaceTokens(string pattern, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig, bool escape = false)
        {
            return TitleRegex.Replace(pattern, match => ReplaceToken(match, tokenHandlers, namingConfig, escape));
        }

        private string ReplaceToken(Match match, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig, bool escape)
        {
            if (match.Groups["escaped"].Success)
            {
                if (escape)
                {
                    return match.Value;
                }
                else if (match.Value == "{{")
                {
                    return "{";
                }
                else if (match.Value == "}}")
                {
                    return "}";
                }
            }

            var tokenMatch = new TokenMatch
            {
                RegexMatch = match,
                Prefix = match.Groups["prefix"].Value,
                Separator = match.Groups["separator"].Value,
                Suffix = match.Groups["suffix"].Value,
                Token = match.Groups["token"].Value,
                CustomFormat = match.Groups["customFormat"].Value
            };

            if (tokenMatch.CustomFormat.IsNullOrWhiteSpace())
            {
                tokenMatch.CustomFormat = null;
            }

            var tokenHandler = tokenHandlers.GetValueOrDefault(tokenMatch.Token, m => string.Empty);

            var replacementText = tokenHandler(tokenMatch);

            if (replacementText == null)
            {
                // Preserve original token if handler returned null
                return match.Value;
            }

            replacementText = replacementText.Trim();

            if (tokenMatch.Token.All(t => !char.IsLetter(t) || char.IsLower(t)))
            {
                replacementText = replacementText.ToLower();
            }
            else if (tokenMatch.Token.All(t => !char.IsLetter(t) || char.IsUpper(t)))
            {
                replacementText = replacementText.ToUpper();
            }

            if (!tokenMatch.Separator.IsNullOrWhiteSpace())
            {
                replacementText = replacementText.Replace(" ", tokenMatch.Separator);
            }

            replacementText = CleanFileName(replacementText, namingConfig);

            if (!replacementText.IsNullOrWhiteSpace())
            {
                replacementText = tokenMatch.Prefix + replacementText + tokenMatch.Suffix;
            }

            if (escape)
            {
                replacementText = replacementText.Replace("{", "{{").Replace("}", "}}");
            }

            return replacementText;
        }

        private string FormatNumberTokens(string basePattern, string formatPattern, List<Issue> issues)
        {
            var pattern = string.Empty;

            for (var i = 0; i < issues.Count; i++)
            {
                var patternToReplace = i == 0 ? basePattern : formatPattern;

                pattern += IssueRegex.Replace(patternToReplace, match => ReplaceNumberToken(match.Groups["issue"].Value, issues[i].IssueNumber));
            }

            return ReplaceSeasonTokens(pattern, issues.First().SeasonNumber);
        }

        private string FormatAbsoluteNumberTokens(string basePattern, string formatPattern, List<Issue> issues)
        {
            var pattern = string.Empty;

            for (var i = 0; i < issues.Count; i++)
            {
                var patternToReplace = i == 0 ? basePattern : formatPattern;

                pattern += AbsoluteIssueRegex.Replace(patternToReplace, match => ReplaceNumberToken(match.Groups["absolute"].Value, issues[i].AbsoluteIssueNumber.Value));
            }

            return ReplaceSeasonTokens(pattern, issues.First().SeasonNumber);
        }

        private string FormatRangeNumberTokens(string seasonIssuePattern, string formatPattern, List<Issue> issues)
        {
            var eps = new List<Issue> { issues.First() };

            if (issues.Count > 1)
            {
                eps.Add(issues.Last());
            }

            return FormatNumberTokens(seasonIssuePattern, formatPattern, eps);
        }

        private string ReplaceSeasonTokens(string pattern, int seasonNumber)
        {
            return SeasonRegex.Replace(pattern, match => ReplaceNumberToken(match.Groups["season"].Value, seasonNumber));
        }

        private string ReplaceNumberToken(string token, int value)
        {
            var split = token.Trim('{', '}').Split(':');
            if (split.Length == 1)
            {
                return value.ToString("0");
            }

            return value.ToString(split[1]);
        }

        private IssueFormat[] GetIssueFormat(string pattern)
        {
            return _issueFormatCache.Get(pattern, () => SeasonIssuePatternRegex.Matches(pattern).OfType<Match>()
                .Select(match => new IssueFormat
                {
                    IssueSeparator = match.Groups["issueSeparator"].Value,
                    Separator = match.Groups["separator"].Value,
                    IssuePattern = match.Groups["issue"].Value,
                    SeasonIssuePattern = match.Groups["seasonIssue"].Value,
                }).ToArray());
        }

        private AbsoluteIssueFormat[] GetAbsoluteFormat(string pattern)
        {
            return _absoluteIssueFormatCache.Get(pattern, () => AbsoluteIssuePatternRegex.Matches(pattern).OfType<Match>()
                .Select(match => new AbsoluteIssueFormat
                {
                    Separator = match.Groups["separator"].Value.IsNotNullOrWhiteSpace() ? match.Groups["separator"].Value : "-",
                    AbsoluteIssuePattern = match.Groups["absolute"].Value
                }).ToArray());
        }

        private bool GetPatternHasIssueIdentifier(string pattern)
        {
            return _patternHasIssueIdentifierCache.Get(pattern, () =>
            {
                if (SeasonIssuePatternRegex.IsMatch(pattern))
                {
                    return true;
                }

                if (AbsoluteIssuePatternRegex.IsMatch(pattern))
                {
                    return true;
                }

                if (AirDateRegex.IsMatch(pattern))
                {
                    return true;
                }

                return false;
            });
        }

        private List<string> GetIssueTitles(List<Issue> issues)
        {
            if (issues.Count == 1)
            {
                return new List<string>
                       {
                           issues.First().Title.TrimEnd(IssueTitleTrimCharacters)
                       };
            }

            var titles = issues.Select(c => c.Title.TrimEnd(IssueTitleTrimCharacters))
                                 .Select(CleanupIssueTitle)
                                 .Distinct()
                                 .ToList();

            if (titles.All(t => t.IsNullOrWhiteSpace()))
            {
                titles = issues.Select(c => c.Title.TrimEnd(IssueTitleTrimCharacters))
                                 .Distinct()
                                 .ToList();
            }

            return titles;
        }

        private string GetIssueTitle(List<string> titles, string separator, int maxLength, string formatter)
        {
            var maxFormatterLength = GetMaxLengthFromFormatter(formatter);

            if (maxFormatterLength > 0)
            {
                maxLength = Math.Min(maxLength, maxFormatterLength);
            }

            separator = $" {separator.Trim()} ";

            var joined = string.Join(separator, titles);

            if (joined.GetByteCount() <= maxLength)
            {
                return joined;
            }

            var firstTitle = titles.First();
            var firstTitleLength = firstTitle.GetByteCount();

            if (titles.Count >= 2)
            {
                var lastTitle = titles.Last();
                var lastTitleLength = lastTitle.GetByteCount();
                if (firstTitleLength + lastTitleLength + 3 <= maxLength)
                {
                    return $"{firstTitle.TrimEnd(' ', '.')}{{ellipsis}}{lastTitle}";
                }
            }

            if (titles.Count > 1 && firstTitleLength + 3 <= maxLength)
            {
                return $"{firstTitle.TrimEnd(' ', '.')}{{ellipsis}}";
            }

            if (titles.Count == 1 && firstTitleLength <= maxLength)
            {
                return firstTitle;
            }

            return $"{firstTitle.Truncate(maxLength - 3).TrimEnd(' ', '.')}{{ellipsis}}";
        }

        private string CleanupIssueTitle(string title)
        {
            // this will remove (1),(2) from the end of multi part issues.
            return MultiPartCleanupRegex.Replace(title, string.Empty).Trim();
        }

        private string GetQualityProper(Newspaper newspaper, QualityModel quality)
        {
            if (quality.Revision.Version > 1)
            {
                if (newspaper.NewspaperType == NewspaperTypes.Anime)
                {
                    return "v" + quality.Revision.Version;
                }

                return "Proper";
            }

            return string.Empty;
        }

        private string GetQualityReal(Newspaper newspaper, QualityModel quality)
        {
            if (quality.Revision.Real > 0)
            {
                return "REAL";
            }

            return string.Empty;
        }

        private string GetOriginalTitle(IssueFile issueFile, bool useCurrentFilenameAsFallback)
        {
            if (issueFile.SceneName.IsNullOrWhiteSpace())
            {
                return CleanFileName(GetOriginalFileName(issueFile, useCurrentFilenameAsFallback));
            }

            return CleanFileName(issueFile.SceneName);
        }

        private string GetOriginalFileName(IssueFile issueFile, bool useCurrentFilenameAsFallback)
        {
            if (!useCurrentFilenameAsFallback)
            {
                return string.Empty;
            }

            if (issueFile.RelativePath.IsNullOrWhiteSpace())
            {
                return Path.GetFileNameWithoutExtension(issueFile.Path);
            }

            return Path.GetFileNameWithoutExtension(issueFile.RelativePath);
        }

        private int GetLengthWithoutIssueTitle(string pattern, NamingConfig namingConfig)
        {
            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);
            tokenHandlers["{Issue Title}"] = m => string.Empty;
            tokenHandlers["{Issue CleanTitle}"] = m => string.Empty;
            tokenHandlers["{ellipsis}"] = m => "...";

            var result = ReplaceTokens(pattern, tokenHandlers, namingConfig);

            return result.GetByteCount();
        }

        private string ReplaceReservedDeviceNames(string input)
        {
            // Replace reserved windows device names with an alternative
            return ReservedDeviceNamesRegex.Replace(input, match => match.Value.Replace(".", "_"));
        }

        private static string CleanFileName(string name, NamingConfig namingConfig)
        {
            var result = name;

            if (namingConfig.ReplaceIllegalCharacters)
            {
                // Smart replaces a colon followed by a space with space dash space for a better appearance
                if (namingConfig.ColonReplacementFormat == ColonReplacementFormat.Smart)
                {
                    result = result.Replace(": ", " - ");
                    result = result.Replace(":", "-");
                }
                else
                {
                    var replacement = string.Empty;

                    switch (namingConfig.ColonReplacementFormat)
                    {
                        case ColonReplacementFormat.Dash:
                            replacement = "-";
                            break;
                        case ColonReplacementFormat.SpaceDash:
                            replacement = " -";
                            break;
                        case ColonReplacementFormat.SpaceDashSpace:
                            replacement = " - ";
                            break;
                        case ColonReplacementFormat.Custom:
                            replacement = namingConfig.CustomColonReplacementFormat;
                            break;
                    }

                    result = result.Replace(":", replacement);
                }
            }
            else
            {
                result = result.Replace(":", string.Empty);
            }

            for (var i = 0; i < BadCharacters.Length; i++)
            {
                result = result.Replace(BadCharacters[i], namingConfig.ReplaceIllegalCharacters ? GoodCharacters[i] : string.Empty);
            }

            return result.TrimStart(' ', '.').TrimEnd(' ');
        }

        private string Truncate(string input, string formatter)
        {
            if (input.IsNullOrWhiteSpace())
            {
                return string.Empty;
            }

            var maxLength = GetMaxLengthFromFormatter(formatter);

            if (maxLength == 0 || input.Length <= Math.Abs(maxLength))
            {
                return input;
            }

            if (maxLength < 0)
            {
                return $"{{ellipsis}}{input.Reverse().Truncate(Math.Abs(maxLength) - 3).TrimEnd(' ', '.').Reverse()}";
            }

            return $"{input.Truncate(maxLength - 3).TrimEnd(' ', '.')}{{ellipsis}}";
        }

        private int GetMaxLengthFromFormatter(string formatter)
        {
            int.TryParse(formatter, out var maxCustomLength);

            return maxCustomLength;
        }
    }

    internal sealed class TokenMatch
    {
        public Match RegexMatch { get; set; }
        public string Prefix { get; set; }
        public string Separator { get; set; }
        public string Suffix { get; set; }
        public string Token { get; set; }
        public string CustomFormat { get; set; }

        public string DefaultValue(string defaultValue)
        {
            if (string.IsNullOrEmpty(Prefix) && string.IsNullOrEmpty(Suffix))
            {
                return defaultValue;
            }
            else
            {
                return string.Empty;
            }
        }
    }

    public enum MultiIssueStyle
    {
        Extend = 0,
        Duplicate = 1,
        Repeat = 2,
        Scene = 3,
        Range = 4,
        PrefixedRange = 5
    }

    public enum ColonReplacementFormat
    {
        Delete = 0,
        Dash = 1,
        SpaceDash = 2,
        SpaceDashSpace = 3,
        Smart = 4,
        Custom = 5
    }
}
