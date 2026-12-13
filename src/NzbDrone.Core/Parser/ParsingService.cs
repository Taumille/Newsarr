using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser
{
    public interface IParsingService
    {
        Newspaper GetNewspaper(string title);
        FindNewspaperResult GetNewspaperMatch(string title);
        RemoteIssue Map(ParsedIssueInfo parsedIssueInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria = null);
        RemoteIssue Map(ParsedIssueInfo parsedIssueInfo, Newspaper newspaper);
        RemoteIssue Map(ParsedIssueInfo parsedIssueInfo, int newspaperId, IEnumerable<int> issueIds);
        List<Issue> GetIssues(ParsedIssueInfo parsedIssueInfo, Newspaper newspaper, bool sceneSource, SearchCriteriaBase searchCriteria = null);
        ParsedIssueInfo ParseSpecialIssueTitle(ParsedIssueInfo parsedIssueInfo, string releaseTitle, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria = null);
        ParsedIssueInfo ParseSpecialIssueTitle(ParsedIssueInfo parsedIssueInfo, string releaseTitle, Newspaper newspaper);
    }

    public class ParsingService : IParsingService
    {
        private readonly IIssueService _issueService;
        private readonly INewspaperService _newspaperService;
        private readonly ISceneMappingService _sceneMappingService;
        private readonly Logger _logger;

        public ParsingService(IIssueService issueService,
                              INewspaperService newspaperService,
                              ISceneMappingService sceneMappingService,
                              Logger logger)
        {
            _issueService = issueService;
            _newspaperService = newspaperService;
            _sceneMappingService = sceneMappingService;
            _logger = logger;
        }

        public Newspaper GetNewspaper(string title)
        {
            return GetNewspaperMatch(title).Newspaper;
        }

        public FindNewspaperResult GetNewspaperMatch(string title)
        {
            var ambiguousNewspaper = new List<Newspaper>();
            var result = FindNewspaperByTitle(title, ambiguousNewspaper);

            if (result.Newspaper == null && ambiguousNewspaper.Any())
            {
                _logger.Debug("Title {0} matches multiple newspaper: {1}", title, string.Join(", ", ambiguousNewspaper));
                result.AmbiguousNewspaper = ambiguousNewspaper;
            }

            return result;
        }

        private FindNewspaperResult FindNewspaperByTitle(string title, List<Newspaper> ambiguousNewspaper)
        {
            var parsedIssueInfo = Parser.ParseTitle(title);

            if (parsedIssueInfo == null)
            {
                return CreateResult(SelectTitleMatch(_newspaperService.FindAllByTitle(title), ambiguousNewspaper), NewspaperMatchType.Title);
            }

            var tvdbId = _sceneMappingService.FindTvdbId(parsedIssueInfo.NewspaperTitle, parsedIssueInfo.ReleaseTitle, parsedIssueInfo.SeasonNumbers.FirstOrDefault(-1));

            if (tvdbId.HasValue)
            {
                return CreateResult(_newspaperService.FindByTvdbId(tvdbId.Value), NewspaperMatchType.Alias);
            }

            var newspaper = SelectTitleMatch(_newspaperService.FindAllByTitle(parsedIssueInfo.NewspaperTitle), ambiguousNewspaper);

            if (newspaper == null && parsedIssueInfo.NewspaperTitleInfo.AllTitles != null)
            {
                newspaper = GetNewspaperByAllTitles(parsedIssueInfo, ambiguousNewspaper);
            }

            if (newspaper == null)
            {
                newspaper = SelectTitleMatch(_newspaperService.FindAllByTitle(parsedIssueInfo.NewspaperTitleInfo.TitleWithoutYear, parsedIssueInfo.NewspaperTitleInfo.Year), ambiguousNewspaper);
            }

            return CreateResult(newspaper, NewspaperMatchType.Title);
        }

        private static FindNewspaperResult CreateResult(Newspaper newspaper, NewspaperMatchType matchType)
        {
            return new FindNewspaperResult(newspaper, newspaper == null ? NewspaperMatchType.Unknown : matchType);
        }

        private Newspaper GetNewspaperByAllTitles(ParsedIssueInfo parsedIssueInfo, List<Newspaper> ambiguousNewspaper)
        {
            var year = parsedIssueInfo.NewspaperTitleInfo.Year;
            Newspaper foundNewspaper = null;
            int? foundTvdbId = null;

            // Match each title individually, they must all resolve to the same tvdbid
            foreach (var title in parsedIssueInfo.NewspaperTitleInfo.AllTitles)
            {
                Newspaper newspaper = null;

                if (year > 0)
                {
                    newspaper = SelectTitleMatch(_newspaperService.FindAllByTitle(title, year), ambiguousNewspaper);

                    // Fall back to title + year being part of the title, this will allow
                    // matching newspaper with the same name that include the year in the title.
                    if (newspaper == null)
                    {
                        newspaper = SelectTitleMatch(_newspaperService.FindAllByTitle($"{title} {year}"), ambiguousNewspaper);
                    }
                }
                else
                {
                    newspaper = SelectTitleMatch(_newspaperService.FindAllByTitle(title), ambiguousNewspaper);
                }

                var tvdbId = newspaper?.TvdbId;

                if (newspaper == null)
                {
                    tvdbId = _sceneMappingService.FindTvdbId(title, parsedIssueInfo.ReleaseTitle, parsedIssueInfo.SeasonNumbers.FirstOrDefault(-1));
                }

                if (!tvdbId.HasValue)
                {
                    _logger.Trace("Title {0} not matching any newspaper.", title);
                    continue;
                }

                if (foundTvdbId.HasValue && tvdbId != foundTvdbId)
                {
                    _logger.Trace("Title {0} both matches tvdbid {1} and {2}, no newspaper selected.", parsedIssueInfo.NewspaperTitle, foundTvdbId, tvdbId);
                    return null;
                }

                if (foundNewspaper == null)
                {
                    foundNewspaper = newspaper;
                }

                foundTvdbId = tvdbId;
            }

            if (foundNewspaper == null && foundTvdbId.HasValue)
            {
                foundNewspaper = _newspaperService.FindByTvdbId(foundTvdbId.Value);
            }

            return foundNewspaper;
        }

        private Newspaper GetNewspaperAliasTitleAndYear(ParsedIssueInfo parsedIssueInfo)
        {
            var year = parsedIssueInfo.NewspaperTitleInfo.Year;
            var titleWithoutyear = parsedIssueInfo.NewspaperTitleInfo.TitleWithoutYear;
            var tvdbId = _sceneMappingService.FindTvdbId(titleWithoutyear, parsedIssueInfo.ReleaseTitle, parsedIssueInfo.SeasonNumbers.FirstOrDefault(-1));

            if (tvdbId.HasValue)
            {
                var newspaper = _newspaperService.FindByTvdbId(tvdbId.Value);

                if (newspaper != null && newspaper.Year == year)
                {
                    return newspaper;
                }
            }

            return null;
        }

        public RemoteIssue Map(ParsedIssueInfo parsedIssueInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria = null)
        {
            return Map(parsedIssueInfo, tvdbId, tvRageId, imdbId, tmdbId, null, searchCriteria);
        }

        public RemoteIssue Map(ParsedIssueInfo parsedIssueInfo, Newspaper newspaper)
        {
            return Map(parsedIssueInfo, 0, 0, null, 0, newspaper, null);
        }

        public RemoteIssue Map(ParsedIssueInfo parsedIssueInfo, int newspaperId, IEnumerable<int> issueIds)
        {
            return new RemoteIssue
                   {
                       ParsedIssueInfo = parsedIssueInfo,
                       Newspaper = _newspaperService.GetNewspaper(newspaperId),
                       Issues = _issueService.GetIssues(issueIds)
                   };
        }

        private RemoteIssue Map(ParsedIssueInfo parsedIssueInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, Newspaper newspaper, SearchCriteriaBase searchCriteria)
        {
            var remoteIssue = new RemoteIssue
            {
                ParsedIssueInfo = parsedIssueInfo
            };

            if (newspaper == null)
            {
                var newspaperMatch = FindNewspaper(parsedIssueInfo, tvdbId, tvRageId, imdbId, tmdbId, null, searchCriteria);

                if (newspaperMatch != null)
                {
                    newspaper = newspaperMatch.Newspaper;
                    remoteIssue.NewspaperMatchType = newspaperMatch.MatchType;
                    remoteIssue.AmbiguousNewspaper = newspaperMatch.AmbiguousNewspaper;
                }
            }

            if (newspaper != null)
            {
                remoteIssue.Newspaper = newspaper;

                if (ValidateParsedIssueInfo.ValidateForNewspaperType(parsedIssueInfo, newspaper))
                {
                    remoteIssue.Issues = GetIssues(parsedIssueInfo, newspaper, searchCriteria);
                }
            }

            remoteIssue.Languages = parsedIssueInfo.Languages;

            if (remoteIssue.Issues == null)
            {
                remoteIssue.Issues = new List<Issue>();
            }

            if (searchCriteria != null)
            {
                var requestedIssues = searchCriteria.Issues.ToDictionaryIgnoreDuplicates(v => v.Id);
                remoteIssue.IssueRequested = remoteIssue.Issues.Any(v => requestedIssues.ContainsKey(v.Id));
            }

            return remoteIssue;
        }

        public List<Issue> GetIssues(ParsedIssueInfo parsedIssueInfo, Newspaper newspaper, bool sceneSource, SearchCriteriaBase searchCriteria = null)
        {
            return GetIssues(parsedIssueInfo, newspaper, searchCriteria);
        }

        private List<Issue> GetIssues(ParsedIssueInfo parsedIssueInfo, Newspaper newspaper, SearchCriteriaBase searchCriteria)
        {
            // Newspapers are date based, the issue is identified by its publication date.
            if (parsedIssueInfo.AirDate.IsNullOrWhiteSpace())
            {
                return new List<Issue>();
            }

            var issueInfo = GetDailyIssue(newspaper, parsedIssueInfo.AirDate, parsedIssueInfo.DailyPart, searchCriteria);

            if (issueInfo != null)
            {
                return new List<Issue> { issueInfo };
            }

            return new List<Issue>();
        }

        public ParsedIssueInfo ParseSpecialIssueTitle(ParsedIssueInfo parsedIssueInfo, string releaseTitle, int tvdbId, int tvRageId, string imdbId, int tmdbId, SearchCriteriaBase searchCriteria = null)
        {
            if (searchCriteria != null)
            {
                if (tvdbId != 0 && tvdbId == searchCriteria.Newspaper.TvdbId)
                {
                    return ParseSpecialIssueTitle(parsedIssueInfo, releaseTitle, searchCriteria.Newspaper);
                }

                if (tvRageId != 0 && tvRageId == searchCriteria.Newspaper.TvRageId)
                {
                    return ParseSpecialIssueTitle(parsedIssueInfo, releaseTitle, searchCriteria.Newspaper);
                }

                if (imdbId.IsNotNullOrWhiteSpace() && imdbId.Equals(searchCriteria.Newspaper.ImdbId, StringComparison.Ordinal))
                {
                    return ParseSpecialIssueTitle(parsedIssueInfo, releaseTitle, searchCriteria.Newspaper);
                }

                if (tmdbId > 0 && tmdbId == searchCriteria.Newspaper.TmdbId)
                {
                    return ParseSpecialIssueTitle(parsedIssueInfo, releaseTitle, searchCriteria.Newspaper);
                }
            }

            var newspaper = GetNewspaper(releaseTitle);

            if (newspaper == null)
            {
                newspaper = _newspaperService.FindByTitleInexact(releaseTitle);
            }

            if (newspaper == null && tvdbId > 0)
            {
                newspaper = _newspaperService.FindByTvdbId(tvdbId);
            }

            if (newspaper == null && tvRageId > 0)
            {
                newspaper = FindNewspaperByTvRageId(tvRageId, parsedIssueInfo?.NewspaperTitle);
            }

            if (newspaper == null && imdbId.IsNotNullOrWhiteSpace())
            {
                newspaper = FindNewspaperByImdbId(imdbId, parsedIssueInfo?.NewspaperTitle);
            }

            if (newspaper == null && tmdbId > 0)
            {
                newspaper = FindNewspaperByTmdbId(tmdbId, parsedIssueInfo?.NewspaperTitle);
            }

            if (newspaper == null)
            {
                _logger.Debug("No matching newspaper {0}", releaseTitle);
                return null;
            }

            return ParseSpecialIssueTitle(parsedIssueInfo, releaseTitle, newspaper);
        }

        public ParsedIssueInfo ParseSpecialIssueTitle(ParsedIssueInfo parsedIssueInfo, string releaseTitle, Newspaper newspaper)
        {
            return null;
        }

        private FindNewspaperResult FindNewspaper(ParsedIssueInfo parsedIssueInfo, int tvdbId, int tvRageId, string imdbId, int tmdbId, SceneMapping sceneMapping, SearchCriteriaBase searchCriteria)
        {
            Newspaper newspaper = null;

            if (sceneMapping != null)
            {
                if (searchCriteria != null && searchCriteria.Newspaper.TvdbId == sceneMapping.TvdbId)
                {
                    return new FindNewspaperResult(searchCriteria.Newspaper, NewspaperMatchType.Alias);
                }

                newspaper = _newspaperService.FindByTvdbId(sceneMapping.TvdbId);

                if (newspaper == null)
                {
                    _logger.Debug("No matching newspaper {0}", parsedIssueInfo.NewspaperTitle);
                    return null;
                }

                return new FindNewspaperResult(newspaper, NewspaperMatchType.Alias);
            }

            if (searchCriteria != null)
            {
                if (searchCriteria.Newspaper.CleanOriginalTitle.IsNotNullOrWhiteSpace() &&
                    searchCriteria.Newspaper.CleanOriginalTitle == parsedIssueInfo.NewspaperTitle.CleanNewspaperTitle())
                {
                    return new FindNewspaperResult(searchCriteria.Newspaper, NewspaperMatchType.Title);
                }

                if (searchCriteria.Newspaper.CleanTitle == parsedIssueInfo.NewspaperTitle.CleanNewspaperTitle())
                {
                    return new FindNewspaperResult(searchCriteria.Newspaper, NewspaperMatchType.Title);
                }

                if (tvdbId > 0 && tvdbId == searchCriteria.Newspaper.TvdbId)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching newspaper by TVDB ID {0}, an alias may be needed for: {1}", tvdbId, parsedIssueInfo.NewspaperTitle)
                           .Property("TvdbId", tvdbId)
                           .Property("ParsedIssueInfo", parsedIssueInfo)
                           .WriteSentryWarn("TvdbIdMatch", tvdbId.ToString(), parsedIssueInfo.NewspaperTitle)
                           .Log();

                    return new FindNewspaperResult(searchCriteria.Newspaper, NewspaperMatchType.Id);
                }

                if (tvRageId > 0 && tvRageId == searchCriteria.Newspaper.TvRageId && tvdbId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching newspaper by TVRage ID {0}, an alias may be needed for: {1}", tvRageId, parsedIssueInfo.NewspaperTitle)
                           .Property("TvRageId", tvRageId)
                           .Property("ParsedIssueInfo", parsedIssueInfo)
                           .WriteSentryWarn("TvRageIdMatch", tvRageId.ToString(), parsedIssueInfo.NewspaperTitle)
                           .Log();

                    return new FindNewspaperResult(searchCriteria.Newspaper, NewspaperMatchType.Id);
                }

                if (imdbId.IsNotNullOrWhiteSpace() && imdbId.Equals(searchCriteria.Newspaper.ImdbId, StringComparison.Ordinal) && tvdbId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching newspaper by IMDb ID {0}, an alias may be needed for: {1}", imdbId, parsedIssueInfo.NewspaperTitle)
                           .Property("ImdbId", imdbId)
                           .Property("ParsedIssueInfo", parsedIssueInfo)
                           .WriteSentryWarn("ImdbIdMatch", imdbId, parsedIssueInfo.NewspaperTitle)
                           .Log();

                    return new FindNewspaperResult(searchCriteria.Newspaper, NewspaperMatchType.Id);
                }

                if (tmdbId > 0 && tmdbId == searchCriteria.Newspaper.TmdbId && tvdbId <= 0)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching newspaper by TMDb ID {0}, an alias may be needed for: {1}", tmdbId, parsedIssueInfo.NewspaperTitle)
                           .Property("TmdbId", tmdbId)
                           .Property("ParsedIssueInfo", parsedIssueInfo)
                           .WriteSentryWarn("TmdbIdMatch", tmdbId.ToString(), parsedIssueInfo.NewspaperTitle)
                           .Log();

                    return new FindNewspaperResult(searchCriteria.Newspaper, NewspaperMatchType.Id);
                }
            }

            var ambiguousNewspaper = new List<Newspaper>();
            var matchType = NewspaperMatchType.Unknown;
            newspaper = SelectTitleMatch(_newspaperService.FindAllByTitle(parsedIssueInfo.NewspaperTitle), ambiguousNewspaper);

            if (newspaper != null)
            {
                matchType = NewspaperMatchType.Title;
            }

            if (newspaper == null && parsedIssueInfo.NewspaperTitleInfo.AllTitles != null)
            {
                newspaper = GetNewspaperByAllTitles(parsedIssueInfo, ambiguousNewspaper);
                matchType = NewspaperMatchType.Title;
            }

            if (newspaper == null && parsedIssueInfo.NewspaperTitleInfo.Year > 0)
            {
                newspaper = SelectTitleMatch(_newspaperService.FindAllByTitle(parsedIssueInfo.NewspaperTitleInfo.TitleWithoutYear, parsedIssueInfo.NewspaperTitleInfo.Year), ambiguousNewspaper);
                matchType = NewspaperMatchType.Title;

                if (newspaper == null)
                {
                    newspaper = GetNewspaperAliasTitleAndYear(parsedIssueInfo);
                    matchType = NewspaperMatchType.Alias;
                }
            }

            if (newspaper == null && tvdbId > 0)
            {
                newspaper = _newspaperService.FindByTvdbId(tvdbId);

                if (newspaper != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching newspaper by TVDB ID {0}, an alias may be needed for: {1}", tvdbId, parsedIssueInfo.NewspaperTitle)
                           .Property("TvdbId", tvdbId)
                           .Property("ParsedIssueInfo", parsedIssueInfo)
                           .WriteSentryWarn("TvdbIdMatch", tvdbId.ToString(), parsedIssueInfo.NewspaperTitle)
                           .Log();

                    matchType = NewspaperMatchType.Id;
                }
            }

            if (newspaper == null && tvRageId > 0 && tvdbId <= 0)
            {
                newspaper = FindNewspaperByTvRageId(tvRageId, parsedIssueInfo?.NewspaperTitle, ambiguousNewspaper);

                if (newspaper != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching newspaper by TVRage ID {0}, an alias may be needed for: {1}", tvRageId, parsedIssueInfo.NewspaperTitle)
                           .Property("TvRageId", tvRageId)
                           .Property("ParsedIssueInfo", parsedIssueInfo)
                           .WriteSentryWarn("TvRageIdMatch", tvRageId.ToString(), parsedIssueInfo.NewspaperTitle)
                           .Log();

                    matchType = NewspaperMatchType.Id;
                }
            }

            if (newspaper == null && imdbId.IsNotNullOrWhiteSpace() && tvdbId <= 0)
            {
                newspaper = FindNewspaperByImdbId(imdbId, parsedIssueInfo?.NewspaperTitle, ambiguousNewspaper);

                if (newspaper != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching newspaper by IMDb ID {0}, an alias may be needed for: {1}", imdbId, parsedIssueInfo.NewspaperTitle)
                           .Property("ImdbId", imdbId)
                           .Property("ParsedIssueInfo", parsedIssueInfo)
                           .WriteSentryWarn("ImdbIdMatch", imdbId, parsedIssueInfo.NewspaperTitle)
                           .Log();

                    matchType = NewspaperMatchType.Id;
                }
            }

            if (newspaper == null && tmdbId > 0 && tvdbId <= 0)
            {
                newspaper = FindNewspaperByTmdbId(tmdbId, parsedIssueInfo?.NewspaperTitle, ambiguousNewspaper);

                if (newspaper != null)
                {
                    _logger.ForDebugEvent()
                           .Message("Found matching newspaper by TMDb ID {0}, an alias may be needed for: {1}", tmdbId, parsedIssueInfo.NewspaperTitle)
                           .Property("TmdbId", tmdbId)
                           .Property("ParsedIssueInfo", parsedIssueInfo)
                           .WriteSentryWarn("TmdbIdMatch", tmdbId.ToString(), parsedIssueInfo.NewspaperTitle)
                           .Log();

                    matchType = NewspaperMatchType.Id;
                }
            }

            if (newspaper == null && ambiguousNewspaper.Any())
            {
                _logger.Debug("Unable to select a newspaper for {0}, matches multiple newspaper: {1}", parsedIssueInfo.NewspaperTitle, string.Join(", ", ambiguousNewspaper));
                return new FindNewspaperResult(null, NewspaperMatchType.Unknown) { AmbiguousNewspaper = ambiguousNewspaper };
            }

            if (newspaper == null)
            {
                _logger.Debug("No matching newspaper {0}", parsedIssueInfo.NewspaperTitle);
                return null;
            }

            return new FindNewspaperResult(newspaper, matchType);
        }

        private Newspaper FindNewspaperByTvRageId(int tvRageId, string newspaperTitle, List<Newspaper> ambiguousNewspaper = null)
        {
            return SelectNewspaper(_newspaperService.FindByTvRageId(tvRageId), newspaperTitle, ambiguousNewspaper);
        }

        private Newspaper FindNewspaperByImdbId(string imdbId, string newspaperTitle, List<Newspaper> ambiguousNewspaper = null)
        {
            return SelectNewspaper(_newspaperService.FindByImdbId(imdbId), newspaperTitle, ambiguousNewspaper);
        }

        private Newspaper FindNewspaperByTmdbId(int tmdbId, string newspaperTitle, List<Newspaper> ambiguousNewspaper = null)
        {
            return SelectNewspaper(_newspaperService.FindByTmdbId(tmdbId), newspaperTitle, ambiguousNewspaper);
        }

        private Newspaper SelectNewspaper(List<Newspaper> matches, string newspaperTitle, List<Newspaper> ambiguousNewspaper)
        {
            if (matches.Count <= 1)
            {
                return matches.FirstOrDefault();
            }

            var cleanTitle = newspaperTitle?.CleanNewspaperTitle();

            if (cleanTitle.IsNotNullOrWhiteSpace())
            {
                var titleMatches = matches.Where(s => s.CleanTitle == cleanTitle || s.CleanOriginalTitle == cleanTitle).ToList();

                if (titleMatches.Count == 1)
                {
                    return titleMatches.First();
                }
            }

            _logger.Debug("ID matches multiple newspaper ({0}), unable to select one for '{1}'", string.Join(", ", matches), newspaperTitle);

            AddAmbiguousNewspaper(matches, ambiguousNewspaper);

            return null;
        }

        private static Newspaper SelectTitleMatch(List<Newspaper> titleMatches, List<Newspaper> ambiguousNewspaper)
        {
            if (titleMatches.Count == 1)
            {
                return titleMatches.First();
            }

            AddAmbiguousNewspaper(titleMatches, ambiguousNewspaper);

            return null;
        }

        private static void AddAmbiguousNewspaper(List<Newspaper> matches, List<Newspaper> ambiguousNewspaper)
        {
            ambiguousNewspaper?.AddRange(matches.Where(s => ambiguousNewspaper.All(a => a.Id != s.Id)));
        }

        private Issue GetDailyIssue(Newspaper newspaper, string airDate, int? part, SearchCriteriaBase searchCriteria)
        {
            Issue issueInfo = null;

            if (searchCriteria != null)
            {
                issueInfo = searchCriteria.Issues.SingleOrDefault(
                    e => e.AirDate == airDate);
            }

            if (issueInfo == null)
            {
                issueInfo = _issueService.FindIssue(newspaper.Id, airDate, part);
            }

            return issueInfo;
        }
    }
}
