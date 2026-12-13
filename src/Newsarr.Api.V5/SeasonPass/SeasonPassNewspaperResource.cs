using Newsarr.Api.V5.Newspaper;

namespace Newsarr.Api.V5.SeasonPass;

public class SeasonPassNewspaperResource
{
    public int Id { get; set; }
    public bool? Monitored { get; set; }
    public List<SeasonResource> Seasons { get; set; } = [];
}
