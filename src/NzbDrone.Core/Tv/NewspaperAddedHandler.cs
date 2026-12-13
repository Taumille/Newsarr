using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public class NewspaperAddedHandler : IHandle<NewspaperAddedEvent>,
                                      IHandle<NewspaperImportedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;

        public NewspaperAddedHandler(IManageCommandQueue commandQueueManager)
        {
            _commandQueueManager = commandQueueManager;
        }

        public void Handle(NewspaperAddedEvent message)
        {
            _commandQueueManager.Push(new RefreshNewspaperCommand(new List<int> { message.Newspaper.Id }, true));
        }

        public void Handle(NewspaperImportedEvent message)
        {
            _commandQueueManager.PushMany(message.NewspaperIds.Select(s => new RefreshNewspaperCommand(new List<int> { s }, true)).ToList());
        }
    }
}
