using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class NewspaperDeletedEvent : IEvent
    {
        public List<Newspaper> Newspaper { get; private set; }
        public bool DeleteFiles { get; private set; }
        public bool AddImportListExclusion { get; private set; }

        public NewspaperDeletedEvent(List<Newspaper> newspaper, bool deleteFiles, bool addImportListExclusion)
        {
            Newspaper = newspaper;
            DeleteFiles = deleteFiles;
            AddImportListExclusion = addImportListExclusion;
        }
    }
}
