using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaCover
{
    public class MediaCoversUpdatedEvent : IEvent
    {
        public Newspaper Newspaper { get; set; }
        public bool Updated { get; set; }

        public MediaCoversUpdatedEvent(Newspaper newspaper, bool updated)
        {
            Newspaper = newspaper;
            Updated = updated;
        }
    }
}
