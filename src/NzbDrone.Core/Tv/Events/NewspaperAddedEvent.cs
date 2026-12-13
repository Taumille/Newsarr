using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class NewspaperAddedEvent : IEvent
    {
        public Newspaper Newspaper { get; private set; }

        public NewspaperAddedEvent(Newspaper newspaper)
        {
            Newspaper = newspaper;
        }
    }
}
