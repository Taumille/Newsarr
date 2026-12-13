using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Api.V5.Issues;
using Newsarr.Api.V5.Newspaper;
using Newsarr.Http;
using Newsarr.Http.Extensions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V5.History;

[V5ApiController]
public class HistoryController : Controller
{
    private readonly IHistoryService _historyService;
    private readonly ICustomFormatCalculationService _formatCalculator;
    private readonly IUpgradableSpecification _upgradableSpecification;
    private readonly IFailedDownloadService _failedDownloadService;
    private readonly INewspaperService _newspaperService;
    private readonly IIssueService _issueService;

    public HistoryController(IHistoryService historyService,
                         ICustomFormatCalculationService formatCalculator,
                         IUpgradableSpecification upgradableSpecification,
                         IFailedDownloadService failedDownloadService,
                         INewspaperService newspaperService,
                         IIssueService issueService)
    {
        _historyService = historyService;
        _formatCalculator = formatCalculator;
        _upgradableSpecification = upgradableSpecification;
        _failedDownloadService = failedDownloadService;
        _newspaperService = newspaperService;
        _issueService = issueService;
    }

    protected HistoryResource MapToResource(IssueHistory model, bool includeNewspaper, bool includeIssue)
    {
        var resource = model.ToResource(_formatCalculator);

        if (includeNewspaper)
        {
            resource.Newspaper = model.Newspaper.ToResource();
        }

        if (includeIssue)
        {
            resource.Issue = model.Issue.ToResource();
        }

        if (model.Newspaper != null)
        {
            resource.QualityCutoffNotMet = _upgradableSpecification.QualityCutoffNotMet(model.Newspaper.QualityProfile.Value, model.Quality);
        }

        return resource;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<HistoryResource>> GetHistory([FromQuery] PagingRequestResource paging, [FromQuery(Name = "eventType")] int[]? eventTypes, int? issueId, string? downloadId, [FromQuery] int[]? newspaperIds = null, [FromQuery] int[]? languages = null, [FromQuery] int[]? quality = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<HistoryResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<HistoryResource, IssueHistory>(
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "date",
                "newspaper.sortTitle",
                "quality"
            },
            "date",
            SortDirection.Descending);

        if (eventTypes != null && eventTypes.Any())
        {
            pagingSpec.FilterExpressions.Add(v => eventTypes.Contains((int)v.EventType));
        }

        if (issueId.HasValue)
        {
            pagingSpec.FilterExpressions.Add(h => h.IssueId == issueId);
        }

        if (downloadId.IsNotNullOrWhiteSpace())
        {
            pagingSpec.FilterExpressions.Add(h => h.DownloadId == downloadId);
        }

        if (newspaperIds != null && newspaperIds.Any())
        {
            pagingSpec.FilterExpressions.Add(h => newspaperIds.Contains(h.NewspaperId));
        }

        var includeNewspaper = includeSubresources.Contains(HistorySubresource.Newspaper);
        var includeIssue = includeSubresources.Contains(HistorySubresource.Issue);

        return TypedResults.Ok(pagingSpec.ApplyToPage(h => _historyService.Paged(pagingSpec, languages, quality), h => MapToResource(h, includeNewspaper, includeIssue)));
    }

    [HttpGet("since")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetHistorySince(DateTime date, IssueHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var includeNewspaper = includeSubresources.Contains(HistorySubresource.Newspaper);
        var includeIssue = includeSubresources.Contains(HistorySubresource.Issue);

        return TypedResults.Ok(_historyService.Since(date, eventType).Select(h => MapToResource(h, includeNewspaper, includeIssue)).ToList());
    }

    [HttpGet("newspaper")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetNewspaperHistory(int newspaperId, IssueHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var newspaper = _newspaperService.GetNewspaper(newspaperId);
        var includeNewspaper = includeSubresources.Contains(HistorySubresource.Newspaper);
        var includeIssue = includeSubresources.Contains(HistorySubresource.Issue);

        return TypedResults.Ok(_historyService.GetByNewspaper(newspaperId, eventType).Select(h =>
        {
            h.Newspaper = newspaper;

            return MapToResource(h, includeNewspaper, includeIssue);
        }).ToList());
    }

    [HttpGet("season")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetSeasonHistory(int newspaperId, int seasonNumber, IssueHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var newspaper = _newspaperService.GetNewspaper(newspaperId);
        var includeNewspaper = includeSubresources.Contains(HistorySubresource.Newspaper);
        var includeIssue = includeSubresources.Contains(HistorySubresource.Issue);

        return TypedResults.Ok(_historyService.GetBySeason(newspaperId, seasonNumber, eventType).Select(h =>
        {
            h.Newspaper = newspaper;

            return MapToResource(h, includeNewspaper, includeIssue);
        }).ToList());
    }

    [HttpGet("issue")]
    [Produces("application/json")]
    public Ok<List<HistoryResource>> GetIssueHistory(int issueId, IssueHistoryEventType? eventType = null, [FromQuery] HistorySubresource[]? includeSubresources = null)
    {
        var issue = _issueService.GetIssue(issueId);
        var newspaper = _newspaperService.GetNewspaper(issue.NewspaperId);
        var includeNewspaper = includeSubresources.Contains(HistorySubresource.Newspaper);
        var includeIssue = includeSubresources.Contains(HistorySubresource.Issue);

        return TypedResults.Ok(_historyService.GetByIssue(issueId, eventType)
            .Select(h =>
            {
                h.Newspaper = newspaper;
                h.Issue = issue;

                return MapToResource(h, includeNewspaper, includeIssue);
            }).ToList());
    }

    [HttpPost("failed/{id:int}")]
    public NoContent MarkAsFailed([FromRoute] int id)
    {
        _failedDownloadService.MarkAsFailed(id);
        return TypedResults.NoContent();
    }
}
