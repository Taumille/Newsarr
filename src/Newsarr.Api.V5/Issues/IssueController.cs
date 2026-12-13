using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using Newsarr.Http.REST;
using Newsarr.Http.REST.Attributes;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;

namespace Newsarr.Api.V5.Issues;

[V5ApiController]
public class IssueController : IssueControllerWithSignalR
{
    public IssueController(INewspaperService newspaperService,
                         IIssueService issueService,
                         IUpgradableSpecification upgradableSpecification,
                         ICustomFormatCalculationService formatCalculator,
                         IBroadcastSignalRMessage signalRBroadcaster)
        : base(issueService, newspaperService, upgradableSpecification, formatCalculator, signalRBroadcaster)
    {
    }

    [HttpGet]
    [Produces("application/json")]
    public Results<Ok<List<IssueResource>>, BadRequest> GetIssues(int? newspaperId, int? seasonNumber, [FromQuery]List<int> issueIds, int? issueFileId, [FromQuery] IssueSubresource[]? includeSubresources = null)
    {
        var includeNewspaper = includeSubresources.Contains(IssueSubresource.Newspaper);
        var includeIssueFile = includeSubresources.Contains(IssueSubresource.IssueFile);
        var includeImages = includeSubresources.Contains(IssueSubresource.Images);

        if (newspaperId.HasValue)
        {
            if (seasonNumber.HasValue)
            {
                return TypedResults.Ok(MapToResource(_issueService.GetIssuesBySeason(newspaperId.Value, seasonNumber.Value), includeNewspaper, includeIssueFile, includeImages));
            }

            return TypedResults.Ok(MapToResource(_issueService.GetIssueByNewspaper(newspaperId.Value), includeNewspaper, includeIssueFile, includeImages));
        }
        else if (issueIds.Any())
        {
            return TypedResults.Ok(MapToResource(_issueService.GetIssues(issueIds), includeNewspaper, includeIssueFile, includeImages));
        }
        else if (issueFileId.HasValue)
        {
            return TypedResults.Ok(MapToResource(_issueService.GetIssuesByFileId(issueFileId.Value), includeNewspaper, includeIssueFile, includeImages));
        }

        throw new BadRequestException("newspaperId or issueIds must be provided");
    }

    [RestPutById]
    [Consumes("application/json")]
    public Ok<IssueResource> SetIssueMonitored([FromRoute] int id, [FromBody] IssueResource resource)
    {
        _issueService.SetIssueMonitored(id, resource.Monitored);

        resource = MapToResource(_issueService.GetIssue(id), false, false, false);

        return TypedResults.Ok(resource);
    }

    [HttpPut("monitor")]
    [Consumes("application/json")]
    public Ok<List<IssueResource>> SetIssuesMonitored([FromBody] IssuesMonitoredResource resource, [FromQuery] IssueSubresource[]? includeSubresources = null)
    {
        var includeImages = includeSubresources.Contains(IssueSubresource.Images);

        if (resource.IssueIds.Count == 1)
        {
            _issueService.SetIssueMonitored(resource.IssueIds.First(), resource.Monitored);
        }
        else
        {
            _issueService.SetMonitored(resource.IssueIds, resource.Monitored);
        }

        var resources = MapToResource(_issueService.GetIssues(resource.IssueIds), false, false, includeImages);

        return TypedResults.Ok(resources);
    }
}
