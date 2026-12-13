using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public class MissingIssueSearchCommand : Command
    {
        public int? NewspaperId { get; set; }
        public bool Monitored { get; set; }
        public List<int> NewspaperIds { get; set; } = [];
        public List<int> QualityProfileIds { get; set; } = [];
        public List<NewspaperTypes> NewspaperType { get; set; } = [];
        public HashSet<int> NewspaperTags { get; set; } = [];

        public override bool SendUpdatesToClient => true;

        public MissingIssueSearchCommand()
        {
            Monitored = true;
        }

        public MissingIssueSearchCommand(int newspaperId)
        {
            NewspaperId = newspaperId;
            Monitored = true;
        }
    }
}
