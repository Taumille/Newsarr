using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V5.Newspaper;

[V5ApiController("newspaper/monitor")]
public class NewspaperMonitorController : Controller
{
    private readonly INewspaperService _newspaperService;
    private readonly IIssueMonitoredService _issueMonitoredService;

    public NewspaperMonitorController(INewspaperService newspaperService, IIssueMonitoredService issueMonitoredService)
    {
        _newspaperService = newspaperService;
        _issueMonitoredService = issueMonitoredService;
    }

    [HttpPost]
    [Consumes("application/json")]
    public NoContent UpdateAll([FromBody] NewspaperMonitorResource resource)
    {
        var newspaperToUpdate = _newspaperService.GetNewspaper(resource.Newspaper.Select(s => s.Id));

        foreach (var s in resource.Newspaper)
        {
            var newspaper = newspaperToUpdate.Single(c => c.Id == s.Id);

            if (s.Monitored.HasValue)
            {
                newspaper.Monitored = s.Monitored.Value;
            }

            if (resource.MonitoringOptions != null && resource.MonitoringOptions.Monitor == MonitorTypes.None)
            {
                newspaper.Monitored = false;
            }

            _issueMonitoredService.SetIssueMonitoredStatus(newspaper, resource.MonitoringOptions.ToModel());
        }

        return TypedResults.NoContent();
    }
}
