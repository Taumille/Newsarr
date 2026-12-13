namespace Newsarr.Api.V5.Issues;

public class IssuesMonitoredResource
{
    public required List<int> IssueIds { get; set; }
    public bool Monitored { get; set; }
}
