using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Api.V5.Issues;
using Newsarr.Http;
using Newsarr.Http.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;

namespace Newsarr.Api.V5.Wanted;

[V5ApiController("wanted/cutoff")]
public class CutoffController : IssueControllerWithSignalR
{
    private readonly IIssueCutoffService _issueCutoffService;

    public CutoffController(IIssueCutoffService issueCutoffService,
                        IIssueService issueService,
                        INewspaperService newspaperService,
                        IUpgradableSpecification upgradableSpecification,
                        ICustomFormatCalculationService formatCalculator,
                        IBroadcastSignalRMessage signalRBroadcaster)
        : base(issueService, newspaperService, upgradableSpecification, formatCalculator, signalRBroadcaster)
    {
        _issueCutoffService = issueCutoffService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<IssueResource>> GetCutoffUnmetIssues(
        [FromQuery] PagingRequestResource paging,
        [FromQuery] bool monitored = true,
        [FromQuery] List<int>? newspaperIds = null,
        [FromQuery] List<int>? qualityProfileIds = null,
        [FromQuery] List<NewspaperTypes>? newspaperType = null,
        [FromQuery] HashSet<int>? newspaperTags = null,
        [FromQuery] List<int>? quality = null,
        [FromQuery] CutoffSubresource[]? includeSubresources = null)
    {
        var pagingResource = new PagingResource<IssueResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<IssueResource, Issue>(
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "issues.airDateUtc",
                "issues.lastSearchTime",
                "newspaper.sortTitle",
                "quality"
            },
            "issues.airDateUtc",
            SortDirection.Ascending);

        if (monitored)
        {
            pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Newspaper.Monitored == true);
        }
        else
        {
            pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Newspaper.Monitored == false);
        }

        if (newspaperIds?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => newspaperIds.Contains(e.NewspaperId));
        }

        if (qualityProfileIds?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => qualityProfileIds.Contains(e.Newspaper.QualityProfileId));
        }

        if (newspaperType?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(e => newspaperType.Contains(e.Newspaper.NewspaperType));
        }

        var includeNewspaper = includeSubresources.Contains(CutoffSubresource.Newspaper);
        var includeIssueFile = includeSubresources.Contains(CutoffSubresource.IssueFile);
        var includeImages = includeSubresources.Contains(CutoffSubresource.Images);

        var resource = pagingSpec.ApplyToPage(spec => _issueCutoffService.IssuesWhereCutoffUnmet(spec, newspaperTags, quality), v => MapToResource(v, includeNewspaper, includeIssueFile, includeImages));

        return TypedResults.Ok(resource);
    }
}
