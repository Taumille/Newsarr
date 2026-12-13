using NzbDrone.Core.Tv;

namespace Newsarr.Api.V5.SeasonPass;

public class SeasonPassResource
{
    public List<SeasonPassNewspaperResource> Newspaper { get; set; } = [];
    public MonitoringOptionsResource? MonitoringOptions { get; set; }
}

public class MonitoringOptionsResource
{
    public MonitorTypes Monitor { get; set; }
}

public static class MonitoringOptionsResourceMapper
{
    public static MonitoringOptions ToModel(this MonitoringOptionsResource? resource)
    {
        if (resource == null)
        {
            return new MonitoringOptions();
        }

        return new MonitoringOptions
        {
            Monitor = resource.Monitor
        };
    }
}
