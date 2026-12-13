using System.Collections.Generic;
using Newsarr.Api.V3.Issues;
using RestSharp;

namespace NzbDrone.Integration.Test.Client
{
    public class IssueClient : ClientBase<IssueResource>
    {
        public IssueClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey, "issue")
        {
        }

        public List<IssueResource> GetIssuesInNewspaper(int newspaperId)
        {
            var request = BuildRequest("?newspaperId=" + newspaperId.ToString());
            return Get<List<IssueResource>>(request);
        }

        public IssueResource SetMonitored(IssueResource issue)
        {
            var request = BuildRequest(issue.Id.ToString());
            request.AddJsonBody(issue);
            return Put<IssueResource>(request);
        }
    }
}
