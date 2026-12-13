using System;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Download.Pending
{
    public class PendingRelease : ModelBase
    {
        public int NewspaperId { get; set; }
        public string Title { get; set; }
        public DateTime Added { get; set; }
        public ParsedIssueInfo ParsedIssueInfo { get; set; }
        public ReleaseInfo Release { get; set; }
        public PendingReleaseReason Reason { get; set; }
        public PendingReleaseAdditionalInfo AdditionalInfo { get; set; }

        // Not persisted
        public RemoteIssue RemoteIssue { get; set; }

        public PendingRelease Clone()
        {
            return MemberwiseClone() as PendingRelease;
        }
    }

    public class PendingReleaseAdditionalInfo
    {
        public NewspaperMatchType NewspaperMatchType { get; set; }
        public ReleaseSourceType ReleaseSource { get; set; }
    }
}
