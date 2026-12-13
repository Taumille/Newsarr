using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications
{
    public class IssueDeleteMessage
    {
        public string Message { get; set; }
        public Newspaper Newspaper { get; set; }
        public IssueFile IssueFile { get; set; }

        public DeleteMediaFileReason Reason { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }
}
