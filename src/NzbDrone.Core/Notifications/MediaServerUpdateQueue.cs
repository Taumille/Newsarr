using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications
{
    public class MediaServerUpdateQueue<TQueueHost, TItemInfo>
        where TQueueHost : class
    {
        private class UpdateQueue
        {
            public Dictionary<int, UpdateQueueItem<TItemInfo>> Pending { get; } = new Dictionary<int, UpdateQueueItem<TItemInfo>>();
            public bool Refreshing { get; set; }
        }

        private readonly ICached<UpdateQueue> _pendingNewspaperCache;

        public MediaServerUpdateQueue(ICacheManager cacheManager)
        {
            _pendingNewspaperCache = cacheManager.GetRollingCache<UpdateQueue>(typeof(TQueueHost), "pendingNewspaper", TimeSpan.FromDays(1));
        }

        public void Add(string identifier, Newspaper newspaper, TItemInfo info)
        {
            var queue = _pendingNewspaperCache.Get(identifier, () => new UpdateQueue());

            lock (queue)
            {
                var item = queue.Pending.TryGetValue(newspaper.Id, out var value)
                    ? value
                    : new UpdateQueueItem<TItemInfo>(newspaper);

                item.Info.Add(info);

                queue.Pending[newspaper.Id] = item;
            }
        }

        public void ProcessQueue(string identifier, Action<List<UpdateQueueItem<TItemInfo>>> update)
        {
            var queue = _pendingNewspaperCache.Find(identifier);

            if (queue == null)
            {
                return;
            }

            lock (queue)
            {
                if (queue.Refreshing)
                {
                    return;
                }

                queue.Refreshing = true;
            }

            try
            {
                while (true)
                {
                    List<UpdateQueueItem<TItemInfo>> items;

                    lock (queue)
                    {
                        if (queue.Pending.Empty())
                        {
                            queue.Refreshing = false;
                            return;
                        }

                        items = queue.Pending.Values.ToList();
                        queue.Pending.Clear();
                    }

                    update(items);
                }
            }
            catch
            {
                lock (queue)
                {
                    queue.Refreshing = false;
                }

                throw;
            }
        }
    }

    public class UpdateQueueItem<TItemInfo>
    {
        public Newspaper Newspaper { get; set; }
        public HashSet<TItemInfo> Info { get; set; }

        public UpdateQueueItem(Newspaper newspaper)
        {
            Newspaper = newspaper;
            Info = new HashSet<TItemInfo>();
        }
    }
}
