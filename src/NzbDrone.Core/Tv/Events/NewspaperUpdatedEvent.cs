using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class NewspaperUpdatedEvent : IEvent
    {
        public Newspaper Newspaper { get; private set; }

        public NewspaperUpdatedEvent(Newspaper newspaper)
        {
            Newspaper = newspaper;
        }
    }
}
