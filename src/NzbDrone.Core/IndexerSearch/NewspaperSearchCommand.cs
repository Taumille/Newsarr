using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.IndexerSearch
{
    public class NewspaperSearchCommand : Command
    {
        public int NewspaperId { get; set; }

        public override bool SendUpdatesToClient => true;

        public NewspaperSearchCommand()
        {
        }

        public NewspaperSearchCommand(int newspaperId)
        {
            NewspaperId = newspaperId;
        }
    }
}
