using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public class NewspaperEditedService : IHandle<NewspaperEditedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;

        public NewspaperEditedService(IManageCommandQueue commandQueueManager)
        {
            _commandQueueManager = commandQueueManager;
        }

        public void Handle(NewspaperEditedEvent message)
        {
            if (message.Newspaper.NewspaperType != message.OldNewspaper.NewspaperType ||
                message.Newspaper.Language != message.OldNewspaper.Language ||
                message.Newspaper.SeasonType != message.OldNewspaper.SeasonType)
            {
                _commandQueueManager.Push(new RefreshNewspaperCommand([message.Newspaper.Id], false));
            }
        }
    }
}
