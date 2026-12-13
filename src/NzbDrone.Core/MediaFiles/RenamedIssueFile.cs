namespace NzbDrone.Core.MediaFiles
{
    public class RenamedIssueFile
    {
        public IssueFile IssueFile { get; set; }
        public string PreviousPath { get; set; }
        public string PreviousRelativePath { get; set; }
    }
}
