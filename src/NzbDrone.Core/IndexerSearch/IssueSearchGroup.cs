using System.Collections.Generic;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public class IssueSearchGroup
    {
        public int NewspaperId { get; set; }
        public int SeasonNumber { get; set; }
        public List<Issue> Issues { get; set; }
    }
}
