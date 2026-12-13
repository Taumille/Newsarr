using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.MediaFiles.Commands
{
    public class DeleteNewspaperFilesCommand : Command
    {
        public List<int> NewspaperIds { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;

        public DeleteNewspaperFilesCommand()
        {
            NewspaperIds = new List<int>();
        }
    }
}
