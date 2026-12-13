using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface IIssueService
    {
        Issue GetIssue(int id);
        List<Issue> GetIssues(IEnumerable<int> ids);
        Issue FindIssue(int newspaperId, int absoluteIssueNumber);
        Issue FindIssueByTitle(int newspaperId, string releaseTitle);
        Issue FindIssue(int newspaperId, string date, int? part);
        List<Issue> GetIssueByNewspaper(int newspaperId);
        List<Issue> GetIssuesByNewspaper(List<int> newspaperIds);
        List<Issue> IssuesWithFiles(int newspaperId);
        PagingSpec<Issue> IssuesWithoutFiles(PagingSpec<Issue> pagingSpec, bool includeSpecials, HashSet<int> newspaperTags = null);
        List<Issue> GetIssuesByFileId(int issueFileId);
        void UpdateIssue(Issue issue);
        void SetIssueMonitored(int issueId, bool monitored);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        void UpdateIssues(List<Issue> issues);
        void UpdateLastSearchTime(List<Issue> issues);
        List<Issue> IssuesBetweenDates(DateTime start, DateTime end, bool includeUnmonitored, bool includeSpecials);
        void InsertMany(List<Issue> issues);
        void UpdateMany(List<Issue> issues);
        void DeleteMany(List<Issue> issues);
        void SetIssueMonitoredByNewspaper(int newspaperId, MonitorTypes monitor);
    }

    public class IssueService : IIssueService,
                                  IHandle<IssueFileDeletedEvent>,
                                  IHandle<IssueFileAddedEvent>,
                                  IHandleAsync<NewspaperDeletedEvent>,
                                  IHandleAsync<NewspaperScannedEvent>
    {
        private readonly IIssueRepository _issueRepository;
        private readonly IConfigService _configService;
        private readonly ICached<HashSet<int>> _cache;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public IssueService(IIssueRepository issueRepository, IConfigService configService, ICacheManager cacheManager, IEventAggregator eventAggregator, Logger logger)
        {
            _issueRepository = issueRepository;
            _configService = configService;
            _eventAggregator = eventAggregator;
            _cache = cacheManager.GetCache<HashSet<int>>(GetType());
            _logger = logger;
        }

        public Issue GetIssue(int id)
        {
            return _issueRepository.Get(id);
        }

        public List<Issue> GetIssues(IEnumerable<int> ids)
        {
            return _issueRepository.Get(ids).ToList();
        }

        public Issue FindIssue(int newspaperId, int absoluteIssueNumber)
        {
            return _issueRepository.Find(newspaperId, absoluteIssueNumber);
        }

        public Issue FindIssue(int newspaperId, string date, int? part)
        {
            return FindOneByAirDate(newspaperId, date, part);
        }

        public List<Issue> GetIssueByNewspaper(int newspaperId)
        {
            return _issueRepository.GetIssues(newspaperId).ToList();
        }

        public List<Issue> GetIssuesByNewspaper(List<int> newspaperIds)
        {
            return _issueRepository.GetIssuesByNewspaperIds(newspaperIds).ToList();
        }

        public Issue FindIssueByTitle(int newspaperId, string releaseTitle)
        {
            // TODO: can replace this search mechanism with something smarter/faster/better
            var normalizedReleaseTitle = Parser.Parser.NormalizeIssueTitle(releaseTitle);
            var cleanNormalizedReleaseTitle = Parser.Parser.CleanNewspaperTitle(normalizedReleaseTitle);
            var issues = _issueRepository.GetIssues(newspaperId);

            var possibleMatches = issues.SelectMany(
                issue => new[]
                {
                    new
                    {
                        Position = normalizedReleaseTitle.IndexOf(Parser.Parser.NormalizeIssueTitle(issue.Title), StringComparison.CurrentCultureIgnoreCase),
                        Length = Parser.Parser.NormalizeIssueTitle(issue.Title).Length,
                        Issue = issue
                    },
                    new
                    {
                        Position = cleanNormalizedReleaseTitle.IndexOf(Parser.Parser.CleanNewspaperTitle(Parser.Parser.NormalizeIssueTitle(issue.Title)), StringComparison.CurrentCultureIgnoreCase),
                        Length = Parser.Parser.NormalizeIssueTitle(issue.Title).Length,
                        Issue = issue
                    }
                });

            var matches = possibleMatches
                                .Where(e => e.Issue.Title.Length > 0 && e.Position >= 0)
                                .OrderBy(e => e.Position)
                                .ThenByDescending(e => e.Length)
                                .ToList();

            if (matches.Any())
            {
                return matches.First().Issue;
            }

            return null;
        }

        public List<Issue> IssuesWithFiles(int newspaperId)
        {
            return _issueRepository.IssuesWithFiles(newspaperId);
        }

        public PagingSpec<Issue> IssuesWithoutFiles(PagingSpec<Issue> pagingSpec, bool includeSpecials, HashSet<int> newspaperTags = null)
        {
            return _issueRepository.IssuesWithoutFiles(pagingSpec, includeSpecials, newspaperTags);
        }

        public List<Issue> GetIssuesByFileId(int issueFileId)
        {
            return _issueRepository.GetIssueByFileId(issueFileId);
        }

        public void UpdateIssue(Issue issue)
        {
            _issueRepository.Update(issue);
        }

        public void SetIssueMonitored(int issueId, bool monitored)
        {
            var issue = _issueRepository.Get(issueId);
            _issueRepository.SetMonitoredFlat(issue, monitored);

            _logger.Debug("Monitored flag for Issue:{0} was set to {1}", issueId, monitored);

            _eventAggregator.PublishEvent(new NewspaperIssuesMonitoredChangedEvent([issue.NewspaperId]));
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            var issueIds = ids.ToList();

            _issueRepository.SetMonitored(issueIds, monitored);

            var newspaperIds = _issueRepository.Get(issueIds).Select(e => e.NewspaperId).Distinct().ToList();

            _eventAggregator.PublishEvent(new NewspaperIssuesMonitoredChangedEvent(newspaperIds));
        }

        public void SetIssueMonitoredByNewspaper(int newspaperId, MonitorTypes monitor)
        {
            _issueRepository.SetMonitored(newspaperId, monitor);
        }

        public void UpdateIssues(List<Issue> issues)
        {
            _issueRepository.UpdateMany(issues);
        }

        public void UpdateLastSearchTime(List<Issue> issues)
        {
            _issueRepository.SetFields(issues, e => e.LastSearchTime);
        }

        public List<Issue> IssuesBetweenDates(DateTime start, DateTime end, bool includeUnmonitored, bool includeSpecials)
        {
            var issues = _issueRepository.IssuesBetweenDates(start.ToUniversalTime(), end.ToUniversalTime(), includeUnmonitored, includeSpecials);

            return issues;
        }

        public void InsertMany(List<Issue> issues)
        {
            _issueRepository.InsertMany(issues);
        }

        public void UpdateMany(List<Issue> issues)
        {
            _issueRepository.UpdateMany(issues);
        }

        public void DeleteMany(List<Issue> issues)
        {
            _issueRepository.DeleteMany(issues);
        }

        private Issue FindOneByAirDate(int newspaperId, string date, int? part)
        {
            var issues = _issueRepository.Find(newspaperId, date);

            if (!issues.Any())
            {
                return null;
            }

            if (issues.Count == 1)
            {
                return issues.First();
            }

            _logger.Debug("Multiple issues with the same air date were found, will exclude specials");

            var regularIssues = issues.ToList();

            if (regularIssues.Count == 1 && !part.HasValue)
            {
                _logger.Debug("Left with one issue after excluding specials");
                return regularIssues.First();
            }
            else if (part.HasValue && part.Value <= regularIssues.Count)
            {
                var sortedIssues = regularIssues.OrderBy(e => e.IssueNumber)
                                                .ToList();

                return sortedIssues[part.Value - 1];
            }

            throw new InvalidOperationException($"Multiple issues with the same air date found. Date: {date}");
        }

        public void Handle(IssueFileDeletedEvent message)
        {
            foreach (var issue in GetIssuesByFileId(message.IssueFile.Id))
            {
                _logger.Debug("Detaching issue {0} from file.", issue.Id);

                var unmonitorIssues = _configService.AutoUnmonitorPreviouslyDownloadedIssues;

                var unmonitorForReason = message.Reason != DeleteMediaFileReason.Upgrade &&
                                         message.Reason != DeleteMediaFileReason.ManualOverride &&
                                         message.Reason != DeleteMediaFileReason.MissingFromDisk;

                // If issue is being unlinked because it's missing from disk store it for
                if (message.Reason == DeleteMediaFileReason.MissingFromDisk && unmonitorIssues)
                {
                    lock (_cache)
                    {
                        var ids = _cache.Get(issue.NewspaperId.ToString(), () => new HashSet<int>());

                        ids.Add(issue.Id);
                    }
                }

                _issueRepository.ClearFileId(issue, unmonitorForReason && unmonitorIssues);
            }
        }

        public void Handle(IssueFileAddedEvent message)
        {
            foreach (var issue in message.IssueFile.Issues.Value)
            {
                _issueRepository.SetFileId(issue, message.IssueFile.Id);

                lock (_cache)
                {
                    var ids = _cache.Find(issue.NewspaperId.ToString());

                    if (ids?.Contains(issue.Id) == true)
                    {
                        ids.Remove(issue.Id);
                    }
                }

                _logger.Debug("Linking [{0}] > [{1}]", message.IssueFile.RelativePath, issue);
            }
        }

        public void HandleAsync(NewspaperDeletedEvent message)
        {
            var issues = _issueRepository.GetIssuesByNewspaperIds(message.Newspaper.Select(s => s.Id).ToList());
            _issueRepository.DeleteMany(issues);
        }

        public void HandleAsync(NewspaperScannedEvent message)
        {
            lock (_cache)
            {
                var ids = _cache.Find(message.Newspaper.Id.ToString());

                if (ids?.Any() == true)
                {
                    _issueRepository.SetMonitored(ids, false);
                }

                _cache.Remove(message.Newspaper.Id.ToString());
            }
        }
    }
}
