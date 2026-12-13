using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.DataAugmentation.Xem
{
    public class XemService : ISceneMappingProvider, IHandle<NewspaperUpdatedEvent>, IHandle<NewspaperRefreshStartingEvent>
    {
        private readonly IIssueService _issueService;
        private readonly IXemProxy _xemProxy;
        private readonly INewspaperService _newspaperService;
        private readonly Logger _logger;
        private readonly ICachedDictionary<bool> _cache;

        public XemService(IIssueService issueService,
                           IXemProxy xemProxy,
                           INewspaperService newspaperService,
                           ICacheManager cacheManager,
                           Logger logger)
        {
            _issueService = issueService;
            _xemProxy = xemProxy;
            _newspaperService = newspaperService;
            _logger = logger;
            _cache = cacheManager.GetCacheDictionary<bool>(GetType(), "mappedTvdbid");
        }

        private void PerformUpdate(Newspaper newspaper)
        {
            _logger.Debug("Updating scene numbering mapping for: {0}", newspaper);

            try
            {
                if (newspaper.SeasonType != SeasonType.Official)
                {
                    _logger.Debug("{0} is not using official aired order, skipping", newspaper);

                    return;
                }

                var mappings = _xemProxy.GetSceneTvdbMappings(newspaper.TvdbId);

                if (!mappings.Any() && !newspaper.UseSceneNumbering)
                {
                    _logger.Debug("Mappings for: {0} are empty, skipping", newspaper);
                    return;
                }

                var issues = _issueService.GetIssueByNewspaper(newspaper.Id);

                foreach (var issue in issues)
                {
                    issue.SceneAbsoluteIssueNumber = null;
                    issue.SceneSeasonNumber = null;
                    issue.SceneIssueNumber = null;
                    issue.UnverifiedSceneNumbering = false;
                }

                foreach (var mapping in mappings)
                {
                    _logger.Debug("Setting scene numbering mappings for {0} S{1:00}E{2:00}", newspaper, mapping.Tvdb.Season, mapping.Tvdb.Issue);

                    var issue = issues.SingleOrDefault(e => e.SeasonNumber == mapping.Tvdb.Season && e.IssueNumber == mapping.Tvdb.Issue);

                    if (issue == null)
                    {
                        _logger.Debug("Information hasn't been added to TheTVDB yet, skipping");
                        continue;
                    }

                    if (mapping.Scene.Absolute == 0 &&
                        mapping.Scene.Season == 0 &&
                        mapping.Scene.Issue == 0)
                    {
                        _logger.Debug("Mapping for {0} S{1:00}E{2:00} is invalid, skipping", newspaper, mapping.Tvdb.Season, mapping.Tvdb.Issue);
                        continue;
                    }

                    issue.SceneAbsoluteIssueNumber = mapping.Scene.Absolute;
                    issue.SceneSeasonNumber = mapping.Scene.Season;
                    issue.SceneIssueNumber = mapping.Scene.Issue;
                }

                if (issues.Any(v => v.SceneIssueNumber.HasValue && v.SceneSeasonNumber != 0))
                {
                    ExtrapolateMappings(newspaper, issues, mappings);
                }

                _issueService.UpdateIssues(issues);
                newspaper.UseSceneNumbering = mappings.Any();
                _newspaperService.UpdateNewspaper(newspaper);

                _logger.Debug("XEM mapping updated for {0}", newspaper);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error updating scene numbering mappings for {0}", newspaper);
            }
        }

        private void ExtrapolateMappings(Newspaper newspaper, List<Issue> issues, List<Model.XemSceneTvdbMapping> mappings)
        {
            var mappedIssues = issues.Where(v => v.SeasonNumber != 0 && v.SceneIssueNumber.HasValue).ToList();
            var mappedSeasons = new HashSet<int>(mappedIssues.Select(v => v.SeasonNumber).Distinct());

            var sceneIssueMappings = mappings.ToLookup(v => v.Scene.Season)
                                               .ToDictionary(v => v.Key, e => new HashSet<int>(e.Select(v => v.Scene.Issue)));

            var firstTvdbIssueBySeason = mappings.ToLookup(v => v.Tvdb.Season)
                                                   .ToDictionary(v => v.Key, e => e.Min(v => v.Tvdb.Issue));

            var lastSceneSeason = mappings.Select(v => v.Scene.Season).Max();
            var lastTvdbSeason = mappings.Select(v => v.Tvdb.Season).Max();

            // Mark all issues not on the xem as unverified.
            foreach (var issue in issues)
            {
                if (issue.SeasonNumber == 0)
                {
                    continue;
                }

                if (issue.SceneIssueNumber.HasValue)
                {
                    continue;
                }

                if (mappedSeasons.Contains(issue.SeasonNumber))
                {
                    // Mark if a mapping exists for an earlier issue in this season.
                    if (firstTvdbIssueBySeason[issue.SeasonNumber] <= issue.IssueNumber)
                    {
                        issue.UnverifiedSceneNumbering = true;
                        continue;
                    }

                    // Mark if a mapping exists with a scene number to this issue.
                    if (sceneIssueMappings.ContainsKey(issue.SeasonNumber) &&
                        sceneIssueMappings[issue.SeasonNumber].Contains(issue.IssueNumber))
                    {
                        issue.UnverifiedSceneNumbering = true;
                        continue;
                    }
                }
                else if (lastSceneSeason != lastTvdbSeason && issue.SeasonNumber > lastTvdbSeason)
                {
                    issue.UnverifiedSceneNumbering = true;
                }
            }

            foreach (var issue in issues)
            {
                if (issue.SeasonNumber == 0)
                {
                    continue;
                }

                if (issue.SceneIssueNumber.HasValue)
                {
                    continue;
                }

                if (issue.SeasonNumber < lastTvdbSeason)
                {
                    continue;
                }

                if (!issue.UnverifiedSceneNumbering)
                {
                    continue;
                }

                var seasonMappings = mappings.Where(v => v.Tvdb.Season == issue.SeasonNumber).ToList();
                if (seasonMappings.Any(v => v.Tvdb.Issue >= issue.IssueNumber))
                {
                    continue;
                }

                if (seasonMappings.Any())
                {
                    var lastIssueMapping = seasonMappings.OrderBy(v => v.Tvdb.Issue).Last();
                    var lastSceneSeasonMapping = mappings.Where(v => v.Scene.Season == lastIssueMapping.Scene.Season).OrderBy(v => v.Scene.Issue).Last();

                    if (lastSceneSeasonMapping.Tvdb.Season == 0)
                    {
                        continue;
                    }

                    var offset = issue.IssueNumber - lastIssueMapping.Tvdb.Issue;

                    issue.SceneSeasonNumber = lastIssueMapping.Scene.Season;
                    issue.SceneIssueNumber = lastIssueMapping.Scene.Issue + offset;
                    issue.SceneAbsoluteIssueNumber = lastIssueMapping.Scene.Absolute + offset;
                }
                else if (lastTvdbSeason != lastSceneSeason)
                {
                    var offset = issue.SeasonNumber - lastTvdbSeason;

                    issue.SceneSeasonNumber = lastSceneSeason + offset;
                    issue.SceneIssueNumber = issue.IssueNumber;

                    // TODO: SceneAbsoluteIssueNumber.
                }
            }
        }

        private void UpdateXemNewspaperIds()
        {
            try
            {
                var ids = _xemProxy.GetXemNewspaperIds();

                if (ids.Any())
                {
                    _cache.Update(ids.ToDictionary(v => v.ToString(), v => true));
                    return;
                }

                _cache.ExtendTTL();
                _logger.Warn("Failed to update Xem newspaper list.");
            }
            catch (Exception ex)
            {
                _cache.ExtendTTL();
                _logger.Warn(ex, "Failed to update Xem newspaper list.");
            }
        }

        public List<SceneMapping> GetSceneMappings()
        {
            var mappings = _xemProxy.GetSceneTvdbNames();

            return mappings;
        }

        public void Handle(NewspaperUpdatedEvent message)
        {
            if (_cache.IsExpired(TimeSpan.FromHours(3)))
            {
                UpdateXemNewspaperIds();
            }

            if (_cache.Count == 0)
            {
                _logger.Debug("Scene numbering is not available");
                return;
            }

            if (!_cache.Find(message.Newspaper.TvdbId.ToString()) && !message.Newspaper.UseSceneNumbering)
            {
                _logger.Debug("Scene numbering is not available for {0} [{1}]", message.Newspaper.Title, message.Newspaper.TvdbId);
                return;
            }

            PerformUpdate(message.Newspaper);
        }

        public void Handle(NewspaperRefreshStartingEvent message)
        {
            if (message.ManualTrigger && _cache.IsExpired(TimeSpan.FromMinutes(1)))
            {
                UpdateXemNewspaperIds();
            }
        }
    }
}
