using System;
using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookIssueFile
    {
        public WebhookIssueFile()
        {
        }

        public WebhookIssueFile(IssueFile issueFile)
        {
            Id = issueFile.Id;
            RelativePath = issueFile.RelativePath;
            Path = System.IO.Path.Combine(issueFile.Newspaper.Value.Path, issueFile.RelativePath);
            Quality = issueFile.Quality.Quality.Name;
            QualityVersion = issueFile.Quality.Revision.Version;
            ReleaseGroup = issueFile.ReleaseGroup;
            SceneName = issueFile.SceneName;
            Size = issueFile.Size;
            DateAdded = issueFile.DateAdded;
            Languages = issueFile.Languages;

            if (issueFile.MediaInfo != null)
            {
                MediaInfo = new WebhookIssueFileMediaInfo(issueFile);
            }
        }

        public int Id { get; set; }
        public string RelativePath { get; set; }
        public string Path { get; set; }
        public string Quality { get; set; }
        public int QualityVersion { get; set; }
        public string ReleaseGroup { get; set; }
        public string SceneName { get; set; }
        public long Size { get; set; }
        public DateTime DateAdded { get; set; }
        public List<Language> Languages { get; set; }
        public WebhookIssueFileMediaInfo MediaInfo { get; set; }
        public string SourcePath { get; set; }
        public string RecycleBinPath { get; set; }
    }
}
