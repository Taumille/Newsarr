using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class NewspaperRenamedEvent : IEvent
    {
        public Newspaper Newspaper { get; private set; }
        public List<RenamedIssueFile> RenamedFiles { get; private set; }

        public NewspaperRenamedEvent(Newspaper newspaper, List<RenamedIssueFile> renamedFiles)
        {
            Newspaper = newspaper;
            RenamedFiles = renamedFiles;
        }
    }
}
