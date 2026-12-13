using System.Collections.Generic;
using System.Collections.ObjectModel;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Tv.Events
{
    public class IssueInfoRefreshedEvent : IEvent
    {
        public Newspaper Newspaper { get; set; }
        public ReadOnlyCollection<Issue> Added { get; private set; }
        public ReadOnlyCollection<Issue> Updated { get; private set; }
        public ReadOnlyCollection<Issue> Removed { get; private set; }

        public IssueInfoRefreshedEvent(Newspaper newspaper, IList<Issue> added, IList<Issue> updated, IList<Issue> removed)
        {
            Newspaper = newspaper;
            Added = new ReadOnlyCollection<Issue>(added);
            Updated = new ReadOnlyCollection<Issue>(updated);
            Removed = new ReadOnlyCollection<Issue>(removed);
        }
    }
}
