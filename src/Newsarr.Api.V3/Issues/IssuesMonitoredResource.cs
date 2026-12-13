using System.Collections.Generic;

namespace Newsarr.Api.V3.Issues
{
    public class IssuesMonitoredResource
    {
        public List<int> IssueIds { get; set; }
        public bool Monitored { get; set; }
    }
}
