using NzbDrone.Core.Tv;

namespace Newsarr.Api.V5.Newspaper;

public class NewspaperMonitorResource
{
    public List<NewspaperMonitorNewspaperResource> Newspaper { get; set; } = [];
    public MonitoringOptionsResource? MonitoringOptions { get; set; }
}

public class NewspaperMonitorNewspaperResource
{
    public int Id { get; set; }
    public bool? Monitored { get; set; }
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
