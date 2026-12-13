using System.Collections.Generic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookIssueDeletePayload : WebhookPayload
    {
        public WebhookNewspaper Newspaper { get; set; }
        public List<WebhookIssue> Issues { get; set; }
        public WebhookIssueFile IssueFile { get; set; }
        public DeleteMediaFileReason DeleteReason { get; set; }
    }
}
