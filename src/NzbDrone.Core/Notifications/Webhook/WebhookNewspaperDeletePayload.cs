namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookNewspaperDeletePayload : WebhookPayload
    {
        public WebhookNewspaper Newspaper { get; set; }
        public bool DeletedFiles { get; set; }
    }
}
