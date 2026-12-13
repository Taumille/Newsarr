using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface IIssueRefreshedService
    {
        void Search(Newspaper newspaper);
    }

    public class IssueRefreshedService : IIssueRefreshedService, IHandle<IssueInfoRefreshedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IIssueService _issueService;
        private readonly Logger _logger;
        private readonly ICached<List<int>> _searchCache;

        public IssueRefreshedService(ICacheManager cacheManager,
                                   IManageCommandQueue commandQueueManager,
                                   IIssueService issueService,
                                   Logger logger)
        {
            _commandQueueManager = commandQueueManager;
            _issueService = issueService;
            _logger = logger;
            _searchCache = cacheManager.GetCache<List<int>>(GetType());
        }

        public void Search(Newspaper newspaper)
        {
            var previouslyAired = _searchCache.Find(newspaper.Id.ToString());

            if (previouslyAired != null && previouslyAired.Any())
            {
                var missing = previouslyAired.Select(e => _issueService.GetIssue(e)).Where(e => !e.HasFile).ToList();

                if (missing.Any())
                {
                    _logger.Info("Searching for {MissingCount} issues from '{NewspaperTitle}' that were recently added or had absolute issue number added", missing.Count, newspaper.Title);
                    _commandQueueManager.Push(new IssueSearchCommand(missing.Select(e => e.Id).ToList()));
                }
            }

            _searchCache.Remove(newspaper.Id.ToString());
        }

        public void Handle(IssueInfoRefreshedEvent message)
        {
            if (message.Newspaper.AddOptions == null)
            {
                var toSearch = new List<int>();

                if (!message.Newspaper.Monitored)
                {
                    _logger.Debug("Newspaper is not monitored");
                    return;
                }

                var previouslyAired = message.Added.Where(a =>
                        a.AirDateUtc.HasValue &&
                        a.AirDateUtc.Value.Between(DateTime.UtcNow.AddDays(-14), DateTime.UtcNow.AddDays(1)) &&
                        a.Monitored)
                    .Select(e => e.Id)
                    .ToList();

                if (previouslyAired.Empty())
                {
                    _logger.Debug("Newly added issues all air in the future");
                }

                toSearch.AddRange(previouslyAired);

                var absoluteIssueNumberAdded = message.Updated.Where(a =>
                        a.AbsoluteIssueNumberAdded &&
                        a.AirDateUtc.HasValue &&
                        a.AirDateUtc.Value.Between(DateTime.UtcNow.AddDays(-14), DateTime.UtcNow.AddDays(1)) &&
                        a.Monitored)
                    .Select(e => e.Id)
                    .ToList();

                if (absoluteIssueNumberAdded.Empty())
                {
                    _logger.Debug("No updated issues recently aired and had absolute issue number added");
                }

                toSearch.AddRange(absoluteIssueNumberAdded);

                if (toSearch.Any())
                {
                    _searchCache.Set(message.Newspaper.Id.ToString(), toSearch.Distinct().ToList());
                }
            }
        }
    }
}
