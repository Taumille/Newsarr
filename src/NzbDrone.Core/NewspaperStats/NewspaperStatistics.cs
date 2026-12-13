using System;
using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.NewspaperStats
{
    public class NewspaperStatistics : ResultSet
    {
        public int NewspaperId { get; set; }
        public DateTime? NextAiring { get; set; }
        public DateTime? PreviousAiring { get; set; }
        public DateTime? LastAired { get; set; }
        public int IssueFileCount { get; set; }
        public int IssueCount { get; set; }
        public int TotalIssueCount { get; set; }
        public int MonitoredIssueCount { get; set; }
        public long SizeOnDisk { get; set; }
        public List<string> ReleaseGroups { get; set; }
        public List<ReleaseType> ReleaseTypes { get; set; }
        public List<Quality> IssueFileQualities { get; set; }
        public List<SeasonStatistics> SeasonStatistics { get; set; }
    }
}
