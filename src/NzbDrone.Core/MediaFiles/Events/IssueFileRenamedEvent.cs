using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class IssueFileRenamedEvent : IEvent
    {
        public Newspaper Newspaper { get; private set; }
        public IssueFile IssueFile { get; private set; }
        public string OriginalPath { get; private set; }

        public IssueFileRenamedEvent(Newspaper newspaper, IssueFile issueFile, string originalPath)
        {
            Newspaper = newspaper;
            IssueFile = issueFile;
            OriginalPath = originalPath;
        }
    }
}
