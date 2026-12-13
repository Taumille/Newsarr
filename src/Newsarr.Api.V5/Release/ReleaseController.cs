using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using Newsarr.Http.REST;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Validation;
using HttpStatusCode = System.Net.HttpStatusCode;

namespace Newsarr.Api.V5.Release;

[V5ApiController]
public class ReleaseController : RestController<ReleaseResource>
{
    private readonly IFetchAndParseRss _rssFetcherAndParser;
    private readonly ISearchForReleases _releaseSearchService;
    private readonly IMakeDownloadDecision _downloadDecisionMaker;
    private readonly IPrioritizeDownloadDecision _prioritizeDownloadDecision;
    private readonly IDownloadService _downloadService;
    private readonly INewspaperService _newspaperService;
    private readonly IIssueService _issueService;
    private readonly IParsingService _parsingService;
    private readonly IHistoryService _historyService;
    private readonly Logger _logger;

    private readonly QualityProfile _qualityProfile;
    private readonly ICached<RemoteIssue> _remoteIssueCache;

    public ReleaseController(IFetchAndParseRss rssFetcherAndParser,
                         ISearchForReleases releaseSearchService,
                         IMakeDownloadDecision downloadDecisionMaker,
                         IPrioritizeDownloadDecision prioritizeDownloadDecision,
                         IDownloadService downloadService,
                         INewspaperService newspaperService,
                         IIssueService issueService,
                         IParsingService parsingService,
                         IHistoryService historyService,
                         ICacheManager cacheManager,
                         IQualityProfileService qualityProfileService,
                         Logger logger)
    {
        _rssFetcherAndParser = rssFetcherAndParser;
        _releaseSearchService = releaseSearchService;
        _downloadDecisionMaker = downloadDecisionMaker;
        _prioritizeDownloadDecision = prioritizeDownloadDecision;
        _downloadService = downloadService;
        _newspaperService = newspaperService;
        _issueService = issueService;
        _parsingService = parsingService;
        _historyService = historyService;
        _logger = logger;

        _qualityProfile = qualityProfileService.GetDefaultProfile(string.Empty);
        _remoteIssueCache = cacheManager.GetCache<RemoteIssue>(GetType(), "remoteIssues");

        PostValidator.RuleFor(s => s.Release).NotNull();
        PostValidator.RuleFor(s => s.Release!.IndexerId).ValidId();
        PostValidator.RuleFor(s => s.Release!.Guid).NotEmpty();
    }

    [NonAction]
    public override Results<Ok<ReleaseResource>, NotFound> GetResourceByIdWithErrorHandler(int id)
    {
        return base.GetResourceByIdWithErrorHandler(id);
    }

    protected override ReleaseResource GetResourceById(int id)
    {
        throw new NotImplementedException();
    }

    [HttpPost]
    [Consumes("application/json")]
    public async Task<Results<Ok<ReleaseGrabResource>, NotFound>> DownloadRelease([FromBody] ReleaseGrabResource release)
    {
        var remoteIssue = _remoteIssueCache.Find(GetCacheKey(release));

        if (remoteIssue == null)
        {
            _logger.Debug("Couldn't find requested release in cache, cache timeout probably expired.");

            throw new NzbDroneClientException(HttpStatusCode.NotFound, "Couldn't find requested release in cache, try searching again");
        }

        try
        {
            if (release.Override != null)
            {
                var overrideInfo = release.Override;

                Ensure.That(overrideInfo.NewspaperId, () => release.Override.NewspaperId).IsNotNull();
                Ensure.That(overrideInfo.IssueIds, () => overrideInfo.IssueIds).IsNotNull();
                Ensure.That(overrideInfo.IssueIds, () => overrideInfo.IssueIds).HasItems();
                Ensure.That(overrideInfo.Quality, () => overrideInfo.Quality).IsNotNull();
                Ensure.That(overrideInfo.Languages, () => overrideInfo.Languages).IsNotNull();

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

                remoteIssue.Newspaper = _newspaperService.GetNewspaper(overrideInfo.NewspaperId!.Value);
                remoteIssue.Issues = _issueService.GetIssues(overrideInfo.IssueIds);
                remoteIssue.ParsedIssueInfo.Quality = overrideInfo.Quality;
                remoteIssue.Languages = overrideInfo.Languages;
            }

            if (remoteIssue.Newspaper == null)
            {
                if (release.SearchInfo?.IssueId.HasValue == true)
                {
                    var issue = _issueService.GetIssue(release.SearchInfo.IssueId.Value);

                    remoteIssue.Newspaper = _newspaperService.GetNewspaper(issue.NewspaperId);
                    remoteIssue.Issues = new List<Issue> { issue };
                }
                else if (release.SearchInfo?.NewspaperId.HasValue == true)
                {
                    var newspaper = _newspaperService.GetNewspaper(release.SearchInfo.NewspaperId.Value);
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

                if (issues.Empty() && release.SearchInfo?.IssueId.HasValue == true)
                {
                    var issue = _issueService.GetIssue(release.SearchInfo.IssueId.Value);

                    issues = new List<Issue> { issue };
                }

                remoteIssue.Issues = issues;
            }

            if (remoteIssue.Issues.Empty())
            {
                throw new NzbDroneClientException(HttpStatusCode.NotFound, "Unable to parse issues in the release, will need to be manually provided");
            }

            await _downloadService.DownloadReport(remoteIssue, release.Override?.DownloadClientId);
        }
        catch (ReleaseDownloadException ex)
        {
            _logger.Error(ex, ex.Message);
            throw new NzbDroneClientException(HttpStatusCode.Conflict, $"Getting release from indexer failed: {ex.Message}");
        }

        return TypedResults.Ok(release);
    }

    [HttpGet]
    [Produces("application/json")]
    public async Task<Results<Ok<List<ReleaseResource>>, BadRequest>> GetReleases(int? newspaperId, int? issueId, int? seasonNumber)
    {
        if (issueId.HasValue)
        {
            return TypedResults.Ok(await GetIssueReleases(issueId.Value));
        }

        if (newspaperId.HasValue && seasonNumber.HasValue)
        {
            return TypedResults.Ok(await GetSeasonReleases(newspaperId.Value, seasonNumber.Value));
        }

        if (newspaperId.HasValue || seasonNumber.HasValue)
        {
            throw new NzbDroneClientException(HttpStatusCode.BadRequest, "newspaperId and seasonNumber must be provided together");
        }

        return TypedResults.Ok(await GetRss());
    }

    private async Task<List<ReleaseResource>> GetIssueReleases(int issueId)
    {
        try
        {
            var decisions = await _releaseSearchService.IssueSearch(issueId, true, true);
            var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);
            var history = _historyService.FindByIssueId(issueId);

            return MapDecisions(prioritizedDecisions, history);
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
            var history = _historyService.GetBySeason(newspaperId, seasonNumber, null);

            return MapDecisions(prioritizedDecisions, history);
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

        return MapDecisions(prioritizedDecisions, new List<IssueHistory>());
    }

    private string GetCacheKey(ReleaseResource resource)
    {
        return string.Concat(resource.Release!.IndexerId, "_", resource.Release!.Guid);
    }

    private string GetCacheKey(ReleaseGrabResource resource)
    {
        return string.Concat(resource.IndexerId, "_", resource.Guid);
    }

    private List<ReleaseResource> MapDecisions(IEnumerable<DownloadDecision> decisions, List<IssueHistory> history)
    {
        var result = new List<ReleaseResource>();

        foreach (var downloadDecision in decisions)
        {
            var release = downloadDecision.MapDecision(result.Count, _qualityProfile);

            release.History = AddHistory(downloadDecision.RemoteIssue.Release, history);
            _remoteIssueCache.Set(GetCacheKey(release), downloadDecision.RemoteIssue, TimeSpan.FromMinutes(30));

            result.Add(release);
        }

        return result;
    }

    private ReleaseHistoryResource? AddHistory(ReleaseInfo release, List<IssueHistory> history)
    {
        var grabbed = history.FirstOrDefault(h => h.EventType == IssueHistoryEventType.Grabbed &&
                                                  ((h.Data.TryGetValue("guid", out var guid) && guid == release.Guid) ||
                                                   (h.Data.TryGetValue("nzbInfoUrl", out var infoUrl) && infoUrl.IsNotNullOrWhiteSpace() && infoUrl.Equals(release.InfoUrl, StringComparison.Ordinal))));

        if (grabbed == null && release.DownloadProtocol == DownloadProtocol.Torrent)
        {
            if (release is not TorrentInfo torrentInfo)
            {
                return null;
            }

            if (torrentInfo.InfoHash.IsNotNullOrWhiteSpace())
            {
                grabbed = history.FirstOrDefault(h => h.EventType == IssueHistoryEventType.Grabbed &&
                                                      ReleaseComparer.SameTorrent(new ReleaseComparerModel(h),
                                                          torrentInfo));
            }

            if (grabbed == null)
            {
                grabbed = history.FirstOrDefault(h => h.EventType == IssueHistoryEventType.Grabbed &&
                                                      h.SourceTitle == release.Title &&
                                                      (DownloadProtocol)Convert.ToInt32(
                                                          h.Data.GetValueOrDefault("protocol")) ==
                                                      DownloadProtocol.Torrent &&
                                                      ReleaseComparer.SameTorrent(new ReleaseComparerModel(h),
                                                          torrentInfo));
            }
        }
        else if (grabbed == null)
        {
            grabbed = history.FirstOrDefault(h => h.EventType == IssueHistoryEventType.Grabbed &&
                                                  ReleaseComparer.SameNzb(new ReleaseComparerModel(h),
                                                      release));
        }

        if (grabbed != null)
        {
            var resource = new ReleaseHistoryResource
            {
                Grabbed = grabbed.Date,
            };

            var failedHistory = history.FirstOrDefault(h => h.EventType == IssueHistoryEventType.DownloadFailed &&
                                                            h.DownloadId == grabbed.DownloadId);

            if (failedHistory != null)
            {
                resource.Failed = failedHistory.Date;
            }

            return resource;
        }

        return null;
    }
}
