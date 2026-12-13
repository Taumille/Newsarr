using System.Collections.Generic;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookRenamePayload : WebhookPayload
    {
        public WebhookNewspaper Newspaper { get; set; }
        public List<WebhookRenamedIssueFile> RenamedIssueFiles { get; set; }
    }
}
