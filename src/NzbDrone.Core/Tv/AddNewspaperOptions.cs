namespace NzbDrone.Core.Tv
{
    public class AddNewspaperOptions : MonitoringOptions
    {
        public bool SearchForMissingIssues { get; set; }
        public bool SearchForCutoffUnmetIssues { get; set; }
    }
}
