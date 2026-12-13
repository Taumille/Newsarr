using System.Collections.Generic;
using System.Net;
using Newsarr.Api.V3.Newspaper;
using RestSharp;

namespace NzbDrone.Integration.Test.Client
{
    public class NewspaperClient : ClientBase<NewspaperResource>
    {
        public NewspaperClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey)
        {
        }

        public List<NewspaperResource> Lookup(string term)
        {
            var request = BuildRequest("lookup");
            request.AddQueryParameter("term", term);
            return Get<List<NewspaperResource>>(request);
        }

        public List<NewspaperResource> Editor(NewspaperEditorResource newspaper)
        {
            var request = BuildRequest("editor");
            request.AddJsonBody(newspaper);
            return Put<List<NewspaperResource>>(request);
        }

        public NewspaperResource Put(NewspaperResource newspaper, bool moveFiles)
        {
            var request = BuildRequest();
            request.AddQueryParameter("moveFiles", moveFiles.ToString());
            request.AddJsonBody(newspaper);
            return Put<NewspaperResource>(request);
        }

        public NewspaperResource Get(string slug, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            var request = BuildRequest(slug);
            return Get<NewspaperResource>(request, statusCode);
        }
    }

    public class SystemInfoClient : ClientBase<NewspaperResource>
    {
        public SystemInfoClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey)
        {
        }
    }
}
