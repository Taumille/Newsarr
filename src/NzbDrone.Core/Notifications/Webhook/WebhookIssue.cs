using System;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookIssue
    {
        public WebhookIssue()
        {
        }

        public WebhookIssue(Issue issue)
        {
            Id = issue.Id;
            SeasonNumber = issue.SeasonNumber;
            IssueNumber = issue.IssueNumber;
            Title = issue.Title;
            Overview = issue.Overview;
            AirDate = issue.AirDate;
            AirDateUtc = issue.AirDateUtc;
            NewspaperId = issue.NewspaperId;
            TvdbId = issue.TvdbId;
            FinaleType = issue.FinaleType;
        }

        public int Id { get; set; }
        public int IssueNumber { get; set; }
        public int SeasonNumber { get; set; }
        public string Title { get; set; }
        public string Overview { get; set; }
        public string AirDate { get; set; }
        public DateTime? AirDateUtc { get; set; }
        public int NewspaperId { get; set; }
        public int TvdbId { get; set; }
        public string FinaleType { get; set; }
    }
}
