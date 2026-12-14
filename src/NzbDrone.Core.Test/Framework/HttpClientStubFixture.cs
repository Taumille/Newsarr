using System.Threading.Tasks;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Framework
{
    [TestFixture]
    public class HttpClientStubFixture : TestBase
    {
        public class SampleResponse
        {
            public string Name { get; set; }
        }

        [Test]
        public void should_return_json_for_get()
        {
            Mocker.StubJson<SampleResponse>("{ \"name\": \"The Guardian\" }");

            var response = Mocker.GetMock<IHttpClient>().Object.Get<SampleResponse>(new HttpRequest("http://example.invalid/"));

            response.Resource.Name.Should().Be("The Guardian");
        }

        [Test]
        public async Task should_return_json_for_get_async()
        {
            Mocker.StubJson<SampleResponse>("{ \"name\": \"The Economist\" }");

            var response = await Mocker.GetMock<IHttpClient>().Object.GetAsync<SampleResponse>(new HttpRequest("http://example.invalid/"));

            response.Resource.Name.Should().Be("The Economist");
        }

        [Test]
        public void should_route_by_request()
        {
            Mocker.StubJson<SampleResponse>("{ \"name\": \"Weekly\" }", r => r.Url.Query.Contains("weekly"));
            Mocker.StubJson<SampleResponse>("{ \"name\": \"Daily\" }", r => r.Url.Query.Contains("daily"));

            var client = Mocker.GetMock<IHttpClient>().Object;

            client.Get<SampleResponse>(new HttpRequest("http://example.invalid/?type=daily")).Resource.Name.Should().Be("Daily");
            client.Get<SampleResponse>(new HttpRequest("http://example.invalid/?type=weekly")).Resource.Name.Should().Be("Weekly");
        }

        [Test]
        public void should_return_raw_body_for_execute()
        {
            Mocker.StubRaw("<rss></rss>");

            var response = Mocker.GetMock<IHttpClient>().Object.Execute(new HttpRequest("http://example.invalid/"));

            response.Content.Should().Be("<rss></rss>");
        }
    }
}
