using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class NewspaperScannedEvent : IEvent
    {
        public Newspaper Newspaper { get; private set; }
        public List<string> PossibleExtraFiles { get; set; }

        public NewspaperScannedEvent(Newspaper newspaper, List<string> possibleExtraFiles)
        {
            Newspaper = newspaper;
            PossibleExtraFiles = possibleExtraFiles;
        }
    }
}
