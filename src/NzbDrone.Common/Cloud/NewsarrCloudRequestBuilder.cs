using NzbDrone.Common.Http;

namespace NzbDrone.Common.Cloud
{
    public interface INewsarrCloudRequestBuilder
    {
        IHttpRequestBuilderFactory Services { get; }
    }

    public class NewsarrCloudRequestBuilder : INewsarrCloudRequestBuilder
    {
        public NewsarrCloudRequestBuilder()
        {
            Services = new HttpRequestBuilder("https://services.sonarr.tv/v1/")
                .CreateFactory();
        }

        public IHttpRequestBuilderFactory Services { get; }
    }
}
