using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class NewspaperBulkEditedEvent : IEvent
    {
        public List<Newspaper> Newspaper { get; private set; }

        public NewspaperBulkEditedEvent(List<Newspaper> newspaper)
        {
            Newspaper = newspaper;
        }
    }
}
