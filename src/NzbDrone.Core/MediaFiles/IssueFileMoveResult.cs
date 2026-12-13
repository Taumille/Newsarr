using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public class IssueFileMoveResult
    {
        public IssueFileMoveResult()
        {
            OldFiles = new List<DeletedIssueFile>();
        }

        public IssueFile IssueFile { get; set; }
        public List<DeletedIssueFile> OldFiles { get; set; }
    }
}
