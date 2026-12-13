using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Validation;
using HttpStatusCode = System.Net.HttpStatusCode;

namespace Newsarr.Api.V3.Indexers
{
    [V3ApiController]
    public class ReleaseController : ReleaseControllerBase
    {
        private readonly IFetchAndParseRss _rssFetcherAndParser;
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IMakeDownloadDecision _downloadDecisionMaker;
        private readonly IPrioritizeDownloadDecision _prioritizeDownloadDecision;
        private readonly IDownloadService _downloadService;
        private readonly INewspaperService _newspaperService;
        private readonly IIssueService _issueService;
        private readonly IParsingService _parsingService;
        private readonly Logger _logger;

        private readonly ICached<RemoteIssue> _remoteIssueCache;

        public ReleaseController(IFetchAndParseRss rssFetcherAndParser,
                             ISearchForReleases releaseSearchService,
                             IMakeDownloadDecision downloadDecisionMaker,
                             IPrioritizeDownloadDecision prioritizeDownloadDecision,
                             IDownloadService downloadService,
                             INewspaperService newspaperService,
                             IIssueService issueService,
                             IParsingService parsingService,
                             ICacheManager cacheManager,
                             IQualityProfileService qualityProfileService,
                             Logger logger)
            : base(qualityProfileService)
        {
            _rssFetcherAndParser = rssFetcherAndParser;
            _releaseSearchService = releaseSearchService;
            _downloadDecisionMaker = downloadDecisionMaker;
            _prioritizeDownloadDecision = prioritizeDownloadDecision;
            _downloadService = downloadService;
            _newspaperService = newspaperService;
            _issueService = issueService;
            _parsingService = parsingService;
            _logger = logger;

            PostValidator.RuleFor(s => s.IndexerId).ValidId();
            PostValidator.RuleFor(s => s.Guid).NotEmpty();

            _remoteIssueCache = cacheManager.GetCache<RemoteIssue>(GetType(), "remoteIssues");
        }

        [HttpPost]
        [Consumes("application/json")]
        public async Task<object> DownloadRelease([FromBody] ReleaseResource release)
        {
            var remoteIssue = _remoteIssueCache.Find(GetCacheKey(release));

            if (remoteIssue == null)
            {
                _logger.Debug("Couldn't find requested release in cache, cache timeout probably expired.");

                throw new NzbDroneClientException(HttpStatusCode.NotFound, "Couldn't find requested release in cache, try searching again");
            }

            try
            {
                if (release.ShouldOverride == true)
                {
                    Ensure.That(release.NewspaperId, () => release.NewspaperId).IsNotNull();
                    Ensure.That(release.IssueIds, () => release.IssueIds).IsNotNull();
                    Ensure.That(release.IssueIds, () => release.IssueIds).HasItems();
                    Ensure.That(release.Quality, () => release.Quality).IsNotNull();
                    Ensure.That(release.Languages, () => release.Languages).IsNotNull();

                    // Clone the remote issue so we don't overwrite anything on the original
                    remoteIssue = new RemoteIssue
                    {
                        Release = remoteIssue.Release,
                        ParsedIssueInfo = remoteIssue.ParsedIssueInfo.JsonClone(),
                        SceneMapping = remoteIssue.SceneMapping,
                        MappedSeasonNumber = remoteIssue.MappedSeasonNumber,
                        IssueRequested = remoteIssue.IssueRequested,
                        DownloadAllowed = remoteIssue.DownloadAllowed,
                        SeedConfiguration = remoteIssue.SeedConfiguration,
                        CustomFormats = remoteIssue.CustomFormats,
                        CustomFormatScore = remoteIssue.CustomFormatScore,
                        NewspaperMatchType = remoteIssue.NewspaperMatchType,
                        ReleaseSource = remoteIssue.ReleaseSource
                    };

                    remoteIssue.Newspaper = _newspaperService.GetNewspaper(release.NewspaperId!.Value);
                    remoteIssue.Issues = _issueService.GetIssues(release.IssueIds);
                    remoteIssue.ParsedIssueInfo.Quality = release.Quality;
                    remoteIssue.Languages = release.Languages;
                }

                if (remoteIssue.Newspaper == null)
                {
                    if (release.IssueId.HasValue)
                    {
                        var issue = _issueService.GetIssue(release.IssueId.Value);

                        remoteIssue.Newspaper = _newspaperService.GetNewspaper(issue.NewspaperId);
                        remoteIssue.Issues = new List<Issue> { issue };
                    }
                    else if (release.NewspaperId.HasValue)
                    {
                        var newspaper = _newspaperService.GetNewspaper(release.NewspaperId.Value);
                        var issues = _parsingService.GetIssues(remoteIssue.ParsedIssueInfo, newspaper, true);

                        if (issues.Empty())
                        {
                            throw new NzbDroneClientException(HttpStatusCode.NotFound, "Unable to parse issues in the release, will need to be manually provided");
                        }

                        remoteIssue.Newspaper = newspaper;
                        remoteIssue.Issues = issues;
                    }
                    else
                    {
                        throw new NzbDroneClientException(HttpStatusCode.NotFound, "Unable to find matching newspaper and issues, will need to be manually provided");
                    }
                }
                else if (remoteIssue.Issues.Empty())
                {
                    var issues = _parsingService.GetIssues(remoteIssue.ParsedIssueInfo, remoteIssue.Newspaper, true);

                    if (issues.Empty() && release.IssueId.HasValue)
                    {
                        var issue = _issueService.GetIssue(release.IssueId.Value);

                        issues = new List<Issue> { issue };
                    }

                    remoteIssue.Issues = issues;
                }

                if (remoteIssue.Issues.Empty())
                {
                    throw new NzbDroneClientException(HttpStatusCode.NotFound, "Unable to parse issues in the release, will need to be manually provided");
                }

                await _downloadService.DownloadReport(remoteIssue, release.DownloadClientId);
            }
            catch (ReleaseDownloadException ex)
            {
                _logger.Error(ex, ex.Message);
                throw new NzbDroneClientException(HttpStatusCode.Conflict, $"Getting release from indexer failed: {ex.Message}");
            }

            return release;
        }

        [HttpGet]
        [Produces("application/json")]
        public async Task<List<ReleaseResource>> GetReleases(int? newspaperId, int? issueId, int? seasonNumber)
        {
            if (issueId.HasValue)
            {
                return await GetIssueReleases(issueId.Value);
            }

            if (newspaperId.HasValue && seasonNumber.HasValue)
            {
                return await GetSeasonReleases(newspaperId.Value, seasonNumber.Value);
            }

            if (newspaperId.HasValue || seasonNumber.HasValue)
            {
                throw new NzbDroneClientException(HttpStatusCode.BadRequest, "newspaperId and seasonNumber must be provided together");
            }

            return await GetRss();
        }

        private async Task<List<ReleaseResource>> GetIssueReleases(int issueId)
        {
            try
            {
                var decisions = await _releaseSearchService.IssueSearch(issueId, true, true);
                var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);

                return MapDecisions(prioritizedDecisions);
            }
            catch (SearchFailedException ex)
            {
                throw new NzbDroneClientException(HttpStatusCode.BadRequest, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Issue search failed: " + ex.Message);
                throw new NzbDroneClientException(HttpStatusCode.InternalServerError, ex.Message);
            }
        }

        private async Task<List<ReleaseResource>> GetSeasonReleases(int newspaperId, int seasonNumber)
        {
            try
            {
                var decisions = await _releaseSearchService.SeasonSearch(newspaperId, seasonNumber, false, false, true, true);
                var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);

                return MapDecisions(prioritizedDecisions);
            }
            catch (SearchFailedException ex)
            {
                throw new NzbDroneClientException(HttpStatusCode.BadRequest, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Season search failed: " + ex.Message);
                throw new NzbDroneClientException(HttpStatusCode.InternalServerError, ex.Message);
            }
        }

        private async Task<List<ReleaseResource>> GetRss()
        {
            var reports = await _rssFetcherAndParser.Fetch();
            var decisions = _downloadDecisionMaker.GetRssDecision(reports);
            var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);

            return MapDecisions(prioritizedDecisions);
        }

        protected override ReleaseResource MapDecision(DownloadDecision decision, int initialWeight)
        {
            var resource = base.MapDecision(decision, initialWeight);
            _remoteIssueCache.Set(GetCacheKey(resource), decision.RemoteIssue, TimeSpan.FromMinutes(30));

            return resource;
        }

        private string GetCacheKey(ReleaseResource resource)
        {
            return string.Concat(resource.IndexerId, "_", resource.Guid);
        }
    }
}
