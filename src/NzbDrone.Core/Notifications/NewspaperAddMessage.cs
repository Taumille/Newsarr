using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications
{
    public class NewspaperAddMessage
    {
        public string Message { get; set; }
        public Newspaper Newspaper { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }
}
