using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V3.SeasonPass
{
    [V3ApiController]
    public class SeasonPassController : Controller
    {
        private readonly INewspaperService _newspaperService;
        private readonly IIssueMonitoredService _issueMonitoredService;

        public SeasonPassController(INewspaperService newspaperService, IIssueMonitoredService issueMonitoredService)
        {
            _newspaperService = newspaperService;
            _issueMonitoredService = issueMonitoredService;
        }

        [HttpPost]
        [Consumes("application/json")]
        public IActionResult UpdateAll([FromBody] SeasonPassResource resource)
        {
            var newspaperToUpdate = _newspaperService.GetNewspaper(resource.Newspaper.Select(s => s.Id));

            foreach (var s in resource.Newspaper)
            {
                var newspaper = newspaperToUpdate.Single(c => c.Id == s.Id);

                if (s.Monitored.HasValue)
                {
                    newspaper.Monitored = s.Monitored.Value;
                }

                if (s.Seasons != null && s.Seasons.Any())
                {
                    foreach (var newspaperSeason in newspaper.Seasons)
                    {
                        var season = s.Seasons.FirstOrDefault(c => c.SeasonNumber == newspaperSeason.SeasonNumber);

                        if (season != null)
                        {
                            newspaperSeason.Monitored = season.Monitored;
                        }
                    }
                }

                if (resource.MonitoringOptions != null && resource.MonitoringOptions.Monitor == MonitorTypes.None)
                {
                    newspaper.Monitored = false;
                }

                _issueMonitoredService.SetIssueMonitoredStatus(newspaper, resource.MonitoringOptions);
            }

            return Accepted(new object());
        }
    }
}
