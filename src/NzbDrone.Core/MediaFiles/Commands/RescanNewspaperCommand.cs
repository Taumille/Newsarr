using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.MediaFiles.Commands
{
    public class RescanNewspaperCommand : Command
    {
        public int? NewspaperId { get; set; }

        public override bool SendUpdatesToClient => true;

        public RescanNewspaperCommand()
        {
        }

        public RescanNewspaperCommand(int newspaperId)
        {
            NewspaperId = newspaperId;
        }
    }
}
