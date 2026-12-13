using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class NewspaperImportedEvent : IEvent
    {
        public List<int> NewspaperIds { get; private set; }

        public NewspaperImportedEvent(List<int> newspaperIds)
        {
            NewspaperIds = newspaperIds;
        }
    }
}
