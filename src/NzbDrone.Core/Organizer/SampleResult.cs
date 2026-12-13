using System.Collections.Generic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Organizer
{
    public class SampleResult
    {
        public string FileName { get; set; }
        public Newspaper Newspaper { get; set; }
        public List<Issue> Issues { get; set; }
        public IssueFile IssueFile { get; set; }
    }
}
