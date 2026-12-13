using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class NewspaperRefreshStartingEvent : IEvent
    {
        public bool ManualTrigger { get; set; }

        public NewspaperRefreshStartingEvent(bool manualTrigger)
        {
            ManualTrigger = manualTrigger;
        }
    }
}
