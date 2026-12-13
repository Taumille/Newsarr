using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch
{
    public class CutoffUnmetIssueSearchCommand : Command
    {
        public int? NewspaperId { get; set; }
        public bool Monitored { get; set; }
        public List<int> NewspaperIds { get; set; } = [];
        public List<int> QualityProfileIds { get; set; } = [];
        public List<NewspaperTypes> NewspaperType { get; set; } = [];
        public HashSet<int> NewspaperTags { get; set; } = [];
        public List<int> Quality { get; set; } = [];

        public override bool SendUpdatesToClient
        {
            get
            {
                return true;
            }
        }

        public CutoffUnmetIssueSearchCommand()
        {
            Monitored = true;
        }

        public CutoffUnmetIssueSearchCommand(int newspaperId)
        {
            NewspaperId = newspaperId;
            Monitored = true;
        }
    }
}
