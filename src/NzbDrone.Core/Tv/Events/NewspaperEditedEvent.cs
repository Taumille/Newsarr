using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class NewspaperEditedEvent : IEvent
    {
        public Newspaper Newspaper { get; private set; }
        public Newspaper OldNewspaper { get; private set; }
        public bool IssuesChanged { get; private set; }

        public NewspaperEditedEvent(Newspaper newspaper, Newspaper oldNewspaper, bool issuesChanged = false)
        {
            Newspaper = newspaper;
            OldNewspaper = oldNewspaper;
            IssuesChanged = issuesChanged;
        }
    }
}
