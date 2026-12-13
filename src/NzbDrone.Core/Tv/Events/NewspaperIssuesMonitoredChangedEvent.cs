using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class NewspaperIssuesMonitoredChangedEvent : IEvent
    {
        public List<int> NewspaperIds { get; private set; }

        public NewspaperIssuesMonitoredChangedEvent(List<int> newspaperIds)
        {
            NewspaperIds = newspaperIds;
        }
    }
}
