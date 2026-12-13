namespace NzbDrone.Core.MediaFiles
{
    public class DeletedIssueFile
    {
        public string RecycleBinPath { get; set; }
        public IssueFile IssueFile { get; set; }

        public DeletedIssueFile(IssueFile issueFile, string recycleBinPath)
        {
            IssueFile = issueFile;
            RecycleBinPath = recycleBinPath;
        }
    }
}
