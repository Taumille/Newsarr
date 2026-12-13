using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public class RenameIssueFilePreview
    {
        public int NewspaperId { get; set; }
        public int SeasonNumber { get; set; }
        public List<int> IssueNumbers { get; set; }
        public int IssueFileId { get; set; }
        public string ExistingPath { get; set; }
        public string NewPath { get; set; }
    }
}
