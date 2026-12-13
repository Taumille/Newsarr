using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Download
{
    public class DownloadCompletedEvent : IEvent
    {
        public TrackedDownload TrackedDownload { get; private set; }
        public Newspaper Newspaper { get; private set; }
        public List<Issue> Issues { get; private set; }
        public List<IssueFile> IssueFiles { get; private set; }
        public GrabbedReleaseInfo Release { get; private set; }

        public DownloadCompletedEvent(TrackedDownload trackedDownload, Newspaper newspaper, List<Issue> issues, List<IssueFile> issueFiles, GrabbedReleaseInfo release)
        {
            TrackedDownload = trackedDownload;
            Newspaper = newspaper;
            Issues = issues;
            IssueFiles = issueFiles;
            Release = release;
        }
    }
}
