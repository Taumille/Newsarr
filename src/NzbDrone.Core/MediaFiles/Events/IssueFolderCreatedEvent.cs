using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class IssueFolderCreatedEvent : IEvent
    {
        public Newspaper Newspaper { get; private set; }
        public IssueFile IssueFile { get; private set; }
        public string NewspaperFolder { get; set; }
        public string SeasonFolder { get; set; }
        public string IssueFolder { get; set; }

        public IssueFolderCreatedEvent(Newspaper newspaper, IssueFile issueFile)
        {
            Newspaper = newspaper;
            IssueFile = issueFile;
        }
    }
}
