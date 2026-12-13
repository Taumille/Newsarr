using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using Newsarr.Http.REST;
using Newsarr.Http.REST.Attributes;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;

namespace Newsarr.Api.V3.Issues
{
    [V3ApiController]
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
        public List<IssueResource> GetIssues(int? newspaperId, int? seasonNumber, [FromQuery]List<int> issueIds, int? issueFileId, bool includeNewspaper = false, bool includeIssueFile = false, bool includeImages = false)
        {
            if (newspaperId.HasValue)
            {
                if (seasonNumber.HasValue)
                {
                    return MapToResource(_issueService.GetIssuesBySeason(newspaperId.Value, seasonNumber.Value), includeNewspaper, includeIssueFile, includeImages);
                }

                return MapToResource(_issueService.GetIssueByNewspaper(newspaperId.Value), includeNewspaper, includeIssueFile, includeImages);
            }
            else if (issueIds.Any())
            {
                return MapToResource(_issueService.GetIssues(issueIds), includeNewspaper, includeIssueFile, includeImages);
            }
            else if (issueFileId.HasValue)
            {
                return MapToResource(_issueService.GetIssuesByFileId(issueFileId.Value), includeNewspaper, includeIssueFile, includeImages);
            }

            throw new BadRequestException("newspaperId or issueIds must be provided");
        }

        [RestPutById]
        [Consumes("application/json")]
        public ActionResult<IssueResource> SetIssueMonitored([FromRoute] int id, [FromBody] IssueResource resource)
        {
            _issueService.SetIssueMonitored(id, resource.Monitored);

            resource = MapToResource(_issueService.GetIssue(id), false, false, false);

            return Accepted(resource);
        }

        [HttpPut("monitor")]
        [Consumes("application/json")]
        public IActionResult SetIssuesMonitored([FromBody] IssuesMonitoredResource resource, [FromQuery] bool includeImages = false)
        {
            if (resource.IssueIds.Count == 1)
            {
                _issueService.SetIssueMonitored(resource.IssueIds.First(), resource.Monitored);
            }
            else
            {
                _issueService.SetMonitored(resource.IssueIds, resource.Monitored);
            }

            var resources = MapToResource(_issueService.GetIssues(resource.IssueIds), false, false, includeImages);

            return Accepted(resources);
        }
    }
}
