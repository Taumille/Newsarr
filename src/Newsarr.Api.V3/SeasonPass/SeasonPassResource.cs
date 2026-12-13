using System.Collections.Generic;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V3.SeasonPass
{
    public class SeasonPassResource
    {
        public List<SeasonPassNewspaperResource> Newspaper { get; set; }
        public MonitoringOptions MonitoringOptions { get; set; }
    }
}
