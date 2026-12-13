using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class NewspaperMovedEvent : IEvent
    {
        public Newspaper Newspaper { get; set; }
        public string SourcePath { get; set; }
        public string DestinationPath { get; set; }

        public NewspaperMovedEvent(Newspaper newspaper, string sourcePath, string destinationPath)
        {
            Newspaper = newspaper;
            SourcePath = sourcePath;
            DestinationPath = destinationPath;
        }
    }
}
