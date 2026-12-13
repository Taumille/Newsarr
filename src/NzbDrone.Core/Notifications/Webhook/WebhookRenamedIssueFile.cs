using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookRenamedIssueFile : WebhookIssueFile
    {
        public WebhookRenamedIssueFile(RenamedIssueFile renamedIssue)
            : base(renamedIssue.IssueFile)
        {
            PreviousRelativePath = renamedIssue.PreviousRelativePath;
            PreviousPath = renamedIssue.PreviousPath;
        }

        public string PreviousRelativePath { get; set; }
        public string PreviousPath { get; set; }
    }
}
