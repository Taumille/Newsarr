using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class NewspaperAddCompletedEvent : IEvent
    {
        public Newspaper Newspaper { get; private set; }

        public NewspaperAddCompletedEvent(Newspaper newspaper)
        {
            Newspaper = newspaper;
        }
    }
}
