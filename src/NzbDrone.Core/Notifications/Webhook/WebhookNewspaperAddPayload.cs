namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookNewspaperAddPayload : WebhookPayload
    {
        public WebhookNewspaper Newspaper { get; set; }
    }
}
