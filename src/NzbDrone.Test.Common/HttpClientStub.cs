using System;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Moq;
using NzbDrone.Common.Http;
using NzbDrone.Test.Common.AutoMoq;

namespace NzbDrone.Test.Common
{
    /// <summary>
    /// Helpers to stub <see cref="IHttpClient"/> so tests never hit the network.
    /// Pair these with recorded fixtures (see NzbDrone.Core.Test/Files).
    /// </summary>
    public static class HttpClientStubExtensions
    {
        /// <summary>
        /// Stub the generic JSON GETs (<c>Get&lt;T&gt;</c> / <c>GetAsync&lt;T&gt;</c>) to
        /// deserialize the given JSON body. Use <paramref name="match"/> to return
        /// different bodies for different requests (e.g. by query string).
        /// </summary>
        public static Mock<IHttpClient> StubJson<T>(this AutoMoqer mocker, string json, Func<HttpRequest, bool> match = null)
            where T : new()
        {
            match ??= _ => true;

            var mock = mocker.GetMock<IHttpClient>();

            mock.Setup(c => c.Get<T>(It.Is<HttpRequest>(r => match(r))))
                .Returns<HttpRequest>(request => Wrap<T>(request, json));

            mock.Setup(c => c.GetAsync<T>(It.Is<HttpRequest>(r => match(r))))
                .Returns<HttpRequest>(request => Task.FromResult(Wrap<T>(request, json)));

            return mock;
        }

        /// <summary>
        /// Stub the raw GETs (<c>Execute</c> / <c>ExecuteAsync</c>) to return the
        /// given body verbatim. Useful for RSS/XML indexer fixtures.
        /// </summary>
        public static Mock<IHttpClient> StubRaw(this AutoMoqer mocker, string body, HttpStatusCode status = HttpStatusCode.OK)
        {
            var mock = mocker.GetMock<IHttpClient>();

            mock.Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(request => new HttpResponse(request, new HttpHeader(), Encoding.UTF8.GetBytes(body), status));

            mock.Setup(c => c.ExecuteAsync(It.IsAny<HttpRequest>()))
                .Returns<HttpRequest>(request => Task.FromResult(new HttpResponse(request, new HttpHeader(), Encoding.UTF8.GetBytes(body), status)));

            return mock;
        }

        private static HttpResponse<T> Wrap<T>(HttpRequest request, string json)
            where T : new()
        {
            return new HttpResponse<T>(new HttpResponse(request, new HttpHeader(), Encoding.UTF8.GetBytes(json)));
        }
    }
}
