using System.Collections.Generic;
using Newsarr.Api.V3.Newspaper;

namespace Newsarr.Api.V3.SeasonPass
{
    public class SeasonPassNewspaperResource
    {
        public int Id { get; set; }
        public bool? Monitored { get; set; }
        public List<SeasonResource> Seasons { get; set; }
    }
}
