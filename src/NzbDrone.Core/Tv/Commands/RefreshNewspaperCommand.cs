using System.Collections.Generic;
using System.Text.Json.Serialization;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Tv.Commands
{
    public class RefreshNewspaperCommand : Command
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int NewspaperId
        {
            get => 0;
            set
            {
                if (NewspaperIds.Empty())
                {
                    NewspaperIds.Add(value);
                }
            }
        }

        public List<int> NewspaperIds { get; set; }
        public bool IsNewNewspaper { get; set; }

        public RefreshNewspaperCommand()
        {
            NewspaperIds = new List<int>();
        }

        public RefreshNewspaperCommand(List<int> newspaperIds, bool isNewNewspaper = false)
        {
            NewspaperIds = newspaperIds;
            IsNewNewspaper = isNewNewspaper;
        }

        public override bool SendUpdatesToClient => true;

        public override bool UpdateScheduledTask => NewspaperIds.Empty();

        public override bool IsLongRunning => true;

        public override string CompletionMessage => "Completed";
    }
}
