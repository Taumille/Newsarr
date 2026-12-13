using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Crypto;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Jobs;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Download.Pending
{
    public interface IPendingReleaseService
    {
        void Add(DownloadDecision decision, PendingReleaseReason reason);
        void AddMany(List<Tuple<DownloadDecision, PendingReleaseReason>> decisions);
        List<ReleaseInfo> GetPending();
        List<RemoteIssue> GetPendingRemoteIssues(int newspaperId);
        List<Queue.Queue> GetPendingQueue();
        Queue.Queue FindPendingQueueItem(int queueId);
        void RemovePendingQueueItems(int queueId);
        RemoteIssue OldestPendingRelease(int newspaperId, int[] issueIds);
        List<Queue.Queue> GetPendingQueueObsolete();
        Queue.Queue FindPendingQueueItemObsolete(int queueId);
        void RemovePendingQueueItemsObsolete(int queueId);
    }

    public class PendingReleaseService : IPendingReleaseService,
                                         IHandle<NewspaperEditedEvent>,
                                         IHandle<NewspaperUpdatedEvent>,
                                         IHandle<NewspaperDeletedEvent>,
                                         IHandle<IssueGrabbedEvent>,
                                         IHandle<RssSyncCompleteEvent>,
                                         IHandle<QualityProfileUpdatedEvent>,
                                         IHandle<ConfigSavedEvent>,
                                         IHandle<ApplicationStartedEvent>
    {
        private readonly IIndexerStatusService _indexerStatusService;
        private readonly IPendingReleaseRepository _repository;
        private readonly INewspaperService _newspaperService;
        private readonly IParsingService _parsingService;
        private readonly IDelayProfileService _delayProfileService;
        private readonly ITaskManager _taskManager;
        private readonly IConfigService _configService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IRemoteIssueAggregationService _aggregationService;
        private readonly IDownloadClientFactory _downloadClientFactory;
        private readonly IIndexerFactory _indexerFactory;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        private static List<PendingRelease> _pendingReleases = new();

        public PendingReleaseService(IIndexerStatusService indexerStatusService,
                                    IPendingReleaseRepository repository,
                                    INewspaperService newspaperService,
                                    IParsingService parsingService,
                                    IDelayProfileService delayProfileService,
                                    ITaskManager taskManager,
                                    IConfigService configService,
                                    ICustomFormatCalculationService formatCalculator,
                                    IRemoteIssueAggregationService aggregationService,
                                    IDownloadClientFactory downloadClientFactory,
                                    IIndexerFactory indexerFactory,
                                    IEventAggregator eventAggregator,
                                    Logger logger)
        {
            _indexerStatusService = indexerStatusService;
            _repository = repository;
            _newspaperService = newspaperService;
            _parsingService = parsingService;
            _delayProfileService = delayProfileService;
            _taskManager = taskManager;
            _configService = configService;
            _formatCalculator = formatCalculator;
            _aggregationService = aggregationService;
            _downloadClientFactory = downloadClientFactory;
            _indexerFactory = indexerFactory;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Add(DownloadDecision decision, PendingReleaseReason reason)
        {
            AddMany(new List<Tuple<DownloadDecision, PendingReleaseReason>> { Tuple.Create(decision, reason) });
        }

        public void AddMany(List<Tuple<DownloadDecision, PendingReleaseReason>> decisions)
        {
            foreach (var newspaperDecisions in decisions.GroupBy(v => v.Item1.RemoteIssue.Newspaper.Id))
            {
                var newspaper = newspaperDecisions.First().Item1.RemoteIssue.Newspaper;
                var alreadyPending = _pendingReleases.Where(p => p.NewspaperId == newspaper.Id).SelectList(s => s.Clone());

                // TODO: Do we need IncludeRemoteIssues?
                alreadyPending = IncludeRemoteIssues(alreadyPending, newspaperDecisions.ToDictionaryIgnoreDuplicates(v => v.Item1.RemoteIssue.Release.Title, v => v.Item1.RemoteIssue));
                var alreadyPendingByIssue = CreateIssueLookup(alreadyPending);

                foreach (var pair in newspaperDecisions)
                {
                    var decision = pair.Item1;
                    var reason = pair.Item2;

                    var issueIds = decision.RemoteIssue.Issues.Select(e => e.Id);

                    var existingReports = issueIds.SelectMany(v => alreadyPendingByIssue[v])
                                                    .Distinct().ToList();

                    var matchingReports = existingReports.Where(MatchingReleasePredicate(decision.RemoteIssue.Release)).ToList();

                    if (matchingReports.Any())
                    {
                        var matchingReport = matchingReports.First();

                        if (matchingReport.Reason != reason)
                        {
                            if (matchingReport.Reason == PendingReleaseReason.DownloadClientUnavailable)
                            {
                                _logger.Debug("The release {0} is already pending with reason {1}, not changing reason", decision.RemoteIssue, matchingReport.Reason);
                            }
                            else
                            {
                                _logger.Debug("The release {0} is already pending with reason {1}, changing to {2}", decision.RemoteIssue, matchingReport.Reason, reason);
                                matchingReport.Reason = reason;
                                _repository.Update(matchingReport);
                            }
                        }
                        else
                        {
                            _logger.Debug("The release {0} is already pending with reason {1}, not adding again", decision.RemoteIssue, reason);
                        }

                        if (matchingReports.Count > 1)
                        {
                            _logger.Debug("The release {0} had {1} duplicate pending, removing duplicates.", decision.RemoteIssue, matchingReports.Count - 1);

                            foreach (var duplicate in matchingReports.Skip(1))
                            {
                                _repository.Delete(duplicate.Id);
                                alreadyPending.Remove(duplicate);
                                alreadyPendingByIssue = CreateIssueLookup(alreadyPending);
                            }
                        }

                        continue;
                    }

                    _logger.Debug("Adding release {0} to pending releases with reason {1}", decision.RemoteIssue, reason);
                    Insert(decision, reason);
                }
            }

            UpdatePendingReleases();
        }

        public List<ReleaseInfo> GetPending()
        {
            var releases = _repository.All().Select(p =>
            {
                var release = p.Release;

                release.PendingReleaseReason = p.Reason;

                return release;
            }).ToList();

            if (releases.Any())
            {
                releases = FilterBlockedIndexers(releases);
            }

            return releases;
        }

        public List<RemoteIssue> GetPendingRemoteIssues(int newspaperId)
        {
            return _pendingReleases.Where(p => p.NewspaperId == newspaperId).Select(p => p.RemoteIssue).ToList();
        }

        public List<Queue.Queue> GetPendingQueue()
        {
            var queued = new List<Queue.Queue>();
            var nextRssSync = new Lazy<DateTime>(() => _taskManager.GetNextExecution(typeof(RssSyncCommand)));
            var pendingReleases = _pendingReleases.Where(p => p.Reason != PendingReleaseReason.Fallback).ToList();

            foreach (var pendingRelease in pendingReleases)
            {
                if (pendingRelease.RemoteIssue.Issues.Empty())
                {
                    var noIssueItem = GetQueueItem(pendingRelease, nextRssSync, []);

                    noIssueItem.ErrorMessage = "Unable to find matching issue(s)";

                    queued.Add(noIssueItem);

                    continue;
                }

                queued.Add(GetQueueItem(pendingRelease, nextRssSync, pendingRelease.RemoteIssue.Issues));
            }

            // Return best quality release for each issue group, this may result in multiple for the same issue if the issues in each release differ
            var deduped = queued.Where(q => q.Issues.Any()).GroupBy(q => q.Issues.Select(e => e.Id)).Select(g =>
            {
                var newspaper = g.First().Newspaper;

                return g.OrderByDescending(e => e.Quality, new QualityModelComparer(newspaper.QualityProfile))
                        .ThenBy(q => PrioritizeDownloadProtocol(q.Newspaper, q.Protocol))
                        .First();
            });

            return deduped.ToList();
        }

        public List<Queue.Queue> GetPendingQueueObsolete()
        {
            var queued = new List<Queue.Queue>();
            var nextRssSync = new Lazy<DateTime>(() => _taskManager.GetNextExecution(typeof(RssSyncCommand)));
            var pendingReleases = _pendingReleases.Where(p => p.Reason != PendingReleaseReason.Fallback).ToList();

            foreach (var pendingRelease in pendingReleases)
            {
                if (pendingRelease.RemoteIssue.Issues.Empty())
                {
                    var noIssueItem = GetQueueItem(pendingRelease, nextRssSync, (Issue)null);

                    noIssueItem.ErrorMessage = "Unable to find matching issue(s)";

                    queued.Add(noIssueItem);

                    continue;
                }

                foreach (var issue in pendingRelease.RemoteIssue.Issues)
                {
                    queued.Add(GetQueueItem(pendingRelease, nextRssSync, issue));
                }
            }

#pragma warning disable CS0612

            // Return best quality release for each issue
            var deduped = queued.Where(q => q.Issue != null).GroupBy(q => q.Issue.Id).Select(g =>
            {
                var newspaper = g.First().Newspaper;

                return g.OrderByDescending(e => e.Quality, new QualityModelComparer(newspaper.QualityProfile))
                    .ThenBy(q => PrioritizeDownloadProtocol(q.Newspaper, q.Protocol))
                    .First();
            });
#pragma warning restore CS0612

            return deduped.ToList();
        }

        public Queue.Queue FindPendingQueueItem(int queueId)
        {
            return GetPendingQueue().SingleOrDefault(p => p.Id == queueId);
        }

        public Queue.Queue FindPendingQueueItemObsolete(int queueId)
        {
            return GetPendingQueueObsolete().SingleOrDefault(p => p.Id == queueId);
        }

        public void RemovePendingQueueItems(int queueId)
        {
            var targetItem = FindPendingRelease(queueId);
            var newspaperReleases = _repository.AllByNewspaperId(targetItem.NewspaperId);

            var releasesToRemove = newspaperReleases.Where(
                c => c.ParsedIssueInfo.SeasonNumbers.SequenceEqual(targetItem.ParsedIssueInfo.SeasonNumbers) &&
                     c.ParsedIssueInfo.IssueNumbers.SequenceEqual(targetItem.ParsedIssueInfo.IssueNumbers));

            _repository.DeleteMany(releasesToRemove.Select(c => c.Id));

            UpdatePendingReleases();
        }

        public void RemovePendingQueueItemsObsolete(int queueId)
        {
            var targetItem = FindPendingReleaseObsolete(queueId);
            var newspaperReleases = _repository.AllByNewspaperId(targetItem.NewspaperId);

            var releasesToRemove = newspaperReleases.Where(
                c => c.ParsedIssueInfo.SeasonNumbers.SequenceEqual(targetItem.ParsedIssueInfo.SeasonNumbers) &&
                     c.ParsedIssueInfo.IssueNumbers.SequenceEqual(targetItem.ParsedIssueInfo.IssueNumbers));

            _repository.DeleteMany(releasesToRemove.Select(c => c.Id));

            UpdatePendingReleases();
        }

        public RemoteIssue OldestPendingRelease(int newspaperId, int[] issueIds)
        {
            var newspaperReleases = GetPendingReleases(newspaperId);

            return newspaperReleases.Select(r => r.RemoteIssue)
                                 .Where(r => r.Issues.Select(e => e.Id).Intersect(issueIds).Any())
                                 .MaxBy(p => p.Release.AgeHours);
        }

        private ILookup<int, PendingRelease> CreateIssueLookup(IEnumerable<PendingRelease> alreadyPending)
        {
            return alreadyPending.SelectMany(v => v.RemoteIssue.Issues
                                                   .Select(d => new { Issue = d, PendingRelease = v }))
                                 .ToLookup(v => v.Issue.Id, v => v.PendingRelease);
        }

        private List<ReleaseInfo> FilterBlockedIndexers(List<ReleaseInfo> releases)
        {
            var blockedIndexers = new HashSet<int>(_indexerStatusService.GetBlockedProviders().Select(v => v.ProviderId));

            return releases.Where(release => !blockedIndexers.Contains(release.IndexerId)).ToList();
        }

        private List<PendingRelease> GetPendingReleases()
        {
            return _pendingReleases;
        }

        private List<PendingRelease> GetPendingReleases(int newspaperId)
        {
            return _pendingReleases.Where(p => p.NewspaperId == newspaperId).ToList();
        }

        private List<PendingRelease> IncludeRemoteIssues(List<PendingRelease> releases, Dictionary<string, RemoteIssue> knownRemoteIssues = null)
        {
            var result = new List<PendingRelease>();

            var newspaperMap = new Dictionary<int, Newspaper>();

            if (knownRemoteIssues != null)
            {
                foreach (var newspaper in knownRemoteIssues.Values.Select(v => v.Newspaper))
                {
                    newspaperMap.TryAdd(newspaper.Id, newspaper);
                }
            }

            foreach (var newspaper in _newspaperService.GetNewspaper(releases.Select(v => v.NewspaperId).Distinct().Where(v => !newspaperMap.ContainsKey(v))))
            {
                newspaperMap[newspaper.Id] = newspaper;
            }

            foreach (var release in releases)
            {
                var newspaper = newspaperMap.GetValueOrDefault(release.NewspaperId);

                // Just in case the newspaper was removed, but wasn't cleaned up yet (housekeeper will clean it up)
                if (newspaper == null)
                {
                    continue;
                }

                // Languages will be empty if added before upgrading to v4, reparsing the languages if they're empty will set it to Unknown or better.
                if (release.ParsedIssueInfo.Languages.Empty())
                {
                    release.ParsedIssueInfo.Languages = LanguageParser.ParseLanguages(release.Title);
                }

                release.RemoteIssue = new RemoteIssue
                {
                    Newspaper = newspaper,
                    NewspaperMatchType = release.AdditionalInfo?.NewspaperMatchType ?? NewspaperMatchType.Unknown,
                    ReleaseSource = release.AdditionalInfo?.ReleaseSource ?? ReleaseSourceType.Unknown,
                    ParsedIssueInfo = release.ParsedIssueInfo,
                    Release = release.Release,
                    MappedSeasonNumber = release.ParsedIssueInfo.SeasonNumbers.Any() ? release.ParsedIssueInfo.SeasonNumbers.First() : null,
                    Issues = new List<Issue>()
                };

                if (knownRemoteIssues != null && knownRemoteIssues.TryGetValue(release.Release.Title, out var knownRemoteIssue))
                {
                    release.RemoteIssue.MappedSeasonNumber = knownRemoteIssue.MappedSeasonNumber;
                    release.RemoteIssue.Issues = knownRemoteIssue.Issues;
                }
                else if (ValidateParsedIssueInfo.ValidateForNewspaperType(release.ParsedIssueInfo, newspaper))
                {
                    try
                    {
                        var remoteIssue = _parsingService.Map(release.ParsedIssueInfo, newspaper);

                        release.RemoteIssue.MappedSeasonNumber = remoteIssue.MappedSeasonNumber;
                        release.RemoteIssue.Issues = remoteIssue.Issues;
                    }
                    catch (InvalidOperationException ex)
                    {
                        _logger.Debug(ex, ex.Message);
                    }
                }

                _aggregationService.Augment(release.RemoteIssue);
                release.RemoteIssue.CustomFormats = _formatCalculator.ParseCustomFormat(release.RemoteIssue, release.Release.Size);

                result.Add(release);
            }

            return result;
        }

        private Queue.Queue GetQueueItem(PendingRelease pendingRelease, Lazy<DateTime> nextRssSync, List<Issue> issues)
        {
            var ect = pendingRelease.Release.PublishDate.AddMinutes(GetDelay(pendingRelease.RemoteIssue));

            if (ect < nextRssSync.Value)
            {
                ect = nextRssSync.Value;
            }
            else
            {
                ect = ect.AddMinutes(_configService.RssSyncInterval);
            }

            var timeLeft = ect.Subtract(DateTime.UtcNow);

            if (timeLeft.TotalSeconds < 0)
            {
                timeLeft = TimeSpan.Zero;
            }

            string downloadClientName = null;
            var indexer = _indexerFactory.Find(pendingRelease.Release.IndexerId);

            if (indexer is { DownloadClientId: > 0 })
            {
                var downloadClient = _downloadClientFactory.Find(indexer.DownloadClientId);

                downloadClientName = downloadClient?.Name;
            }

            var queue = new Queue.Queue
            {
                Id = GetQueueId(pendingRelease),
                Newspaper = pendingRelease.RemoteIssue.Newspaper,
                Issues = issues,
                Languages = pendingRelease.RemoteIssue.Languages,
                Quality = pendingRelease.RemoteIssue.ParsedIssueInfo.Quality,
                Title = pendingRelease.Title,
                Size = pendingRelease.RemoteIssue.Release.Size,
                SizeLeft = pendingRelease.RemoteIssue.Release.Size,
                RemoteIssue = pendingRelease.RemoteIssue,
                TimeLeft = timeLeft,
                EstimatedCompletionTime = ect,
                Added = pendingRelease.Added,
                Status = Enum.TryParse(pendingRelease.Reason.ToString(), out QueueStatus outValue) ? outValue : QueueStatus.Unknown,
                Protocol = pendingRelease.RemoteIssue.Release.DownloadProtocol,
                Indexer = pendingRelease.RemoteIssue.Release.Indexer,
                DownloadClient = downloadClientName
            };

            return queue;
        }

        private Queue.Queue GetQueueItem(PendingRelease pendingRelease, Lazy<DateTime> nextRssSync, Issue issue)
        {
            var ect = pendingRelease.Release.PublishDate.AddMinutes(GetDelay(pendingRelease.RemoteIssue));

            if (ect < nextRssSync.Value)
            {
                ect = nextRssSync.Value;
            }
            else
            {
                ect = ect.AddMinutes(_configService.RssSyncInterval);
            }

            var timeLeft = ect.Subtract(DateTime.UtcNow);

            if (timeLeft.TotalSeconds < 0)
            {
                timeLeft = TimeSpan.Zero;
            }

            string downloadClientName = null;
            var indexer = _indexerFactory.Find(pendingRelease.Release.IndexerId);

            if (indexer is { DownloadClientId: > 0 })
            {
                var downloadClient = _downloadClientFactory.Find(indexer.DownloadClientId);

                downloadClientName = downloadClient?.Name;
            }

            var queue = new Queue.Queue
            {
                Id = GetQueueId(pendingRelease, issue),
                Newspaper = pendingRelease.RemoteIssue.Newspaper,

#pragma warning disable CS0612
                Issue = issue,
#pragma warning restore CS0612

                Languages = pendingRelease.RemoteIssue.Languages,
                Quality = pendingRelease.RemoteIssue.ParsedIssueInfo.Quality,
                Title = pendingRelease.Title,
                Size = pendingRelease.RemoteIssue.Release.Size,
                SizeLeft = pendingRelease.RemoteIssue.Release.Size,
                RemoteIssue = pendingRelease.RemoteIssue,
                TimeLeft = timeLeft,
                EstimatedCompletionTime = ect,
                Added = pendingRelease.Added,
                Status = Enum.TryParse(pendingRelease.Reason.ToString(), out QueueStatus outValue) ? outValue : QueueStatus.Unknown,
                Protocol = pendingRelease.RemoteIssue.Release.DownloadProtocol,
                Indexer = pendingRelease.RemoteIssue.Release.Indexer,
                DownloadClient = downloadClientName
            };

            return queue;
        }

        private void Insert(DownloadDecision decision, PendingReleaseReason reason)
        {
            _repository.Insert(new PendingRelease
            {
                NewspaperId = decision.RemoteIssue.Newspaper.Id,
                ParsedIssueInfo = decision.RemoteIssue.ParsedIssueInfo,
                Release = decision.RemoteIssue.Release,
                Title = decision.RemoteIssue.Release.Title,
                Added = DateTime.UtcNow,
                Reason = reason,
                AdditionalInfo = new PendingReleaseAdditionalInfo
                {
                    NewspaperMatchType = decision.RemoteIssue.NewspaperMatchType,
                    ReleaseSource = decision.RemoteIssue.ReleaseSource
                }
            });
        }

        private void Delete(PendingRelease pendingRelease)
        {
            _repository.Delete(pendingRelease);
        }

        private int GetDelay(RemoteIssue remoteIssue)
        {
            var delayProfile = _delayProfileService.AllForTags(remoteIssue.Newspaper.Tags).OrderBy(d => d.Order).First();
            var delay = delayProfile.GetProtocolDelay(remoteIssue.Release.DownloadProtocol);
            var minimumAge = _configService.MinimumAge;

            return new[] { delay, minimumAge }.Max();
        }

        private void RemoveGrabbed(RemoteIssue remoteIssue)
        {
            var pendingReleases = GetPendingReleases(remoteIssue.Newspaper.Id);
            var issueIds = remoteIssue.Issues.Select(e => e.Id);

            var existingReports = pendingReleases.Where(r => r.RemoteIssue.Issues.Select(e => e.Id)
                                                             .Intersect(issueIds)
                                                             .Any())
                                                             .ToList();

            if (existingReports.Empty())
            {
                return;
            }

            var profile = remoteIssue.Newspaper.QualityProfile;

            foreach (var existingReport in existingReports)
            {
                var compare = new QualityModelComparer(profile).Compare(remoteIssue.ParsedIssueInfo.Quality,
                                                                        existingReport.RemoteIssue.ParsedIssueInfo.Quality);

                // Only remove lower/equal quality pending releases
                // It is safer to retry these releases on the next round than remove it and try to re-add it (if its still in the feed)
                if (compare >= 0)
                {
                    _logger.Debug("Removing previously pending release, as it was grabbed.");
                    Delete(existingReport);
                }
            }
        }

        private void RemoveRejected(List<DownloadDecision> rejected)
        {
            _logger.Debug("Removing failed releases from pending");
            var pending = GetPendingReleases();

            foreach (var rejectedRelease in rejected)
            {
                var matching = pending.Where(MatchingReleasePredicate(rejectedRelease.RemoteIssue.Release));

                foreach (var pendingRelease in matching)
                {
                    _logger.Debug("Removing previously pending release, as it has now been rejected.");
                    Delete(pendingRelease);
                }
            }
        }

        private PendingRelease FindPendingRelease(int queueId)
        {
            return GetPendingReleases().First(p => GetQueueId(p) == queueId);
        }

        private PendingRelease FindPendingReleaseObsolete(int queueId)
        {
            return GetPendingReleases().First(p => p.RemoteIssue.Issues.Any(e => queueId == GetQueueId(p, e)));
        }

        private int GetQueueId(PendingRelease pendingRelease)
        {
            return HashConverter.GetHashInt31(string.Format("pending-{0}", pendingRelease.Id));
        }

        private int GetQueueId(PendingRelease pendingRelease, Issue issue)
        {
            return HashConverter.GetHashInt31(string.Format("pending-{0}-ep{1}", pendingRelease.Id, issue?.Id ?? 0));
        }

        private int PrioritizeDownloadProtocol(Newspaper newspaper, DownloadProtocol downloadProtocol)
        {
            var delayProfile = _delayProfileService.BestForTags(newspaper.Tags);

            if (downloadProtocol == delayProfile.PreferredProtocol)
            {
                return 0;
            }

            return 1;
        }

        private void UpdatePendingReleases()
        {
            _pendingReleases = IncludeRemoteIssues(_repository.All().ToList());

            _eventAggregator.PublishEvent(new PendingReleasesUpdatedEvent());
        }

        public void Handle(NewspaperEditedEvent message)
        {
            UpdatePendingReleases();
        }

        public void Handle(NewspaperUpdatedEvent message)
        {
            UpdatePendingReleases();
        }

        public void Handle(NewspaperDeletedEvent message)
        {
            _repository.DeleteByNewspaperIds(message.Newspaper.Select(m => m.Id).ToList());
            UpdatePendingReleases();
        }

        public void Handle(IssueGrabbedEvent message)
        {
            RemoveGrabbed(message.Issue);
            UpdatePendingReleases();
        }

        public void Handle(RssSyncCompleteEvent message)
        {
            RemoveRejected(message.ProcessedDecisions.Rejected);
            UpdatePendingReleases();
        }

        public void Handle(QualityProfileUpdatedEvent message)
        {
            UpdatePendingReleases();
        }

        public void Handle(ApplicationStartedEvent message)
        {
            UpdatePendingReleases();
        }

        public void Handle(ConfigSavedEvent message)
        {
            UpdatePendingReleases();
        }

        private static Func<PendingRelease, bool> MatchingReleasePredicate(ReleaseInfo release)
        {
            return p => p.Title == release.Title &&
                        p.Release.PublishDate == release.PublishDate &&
                        p.Release.Indexer == release.Indexer;
        }
    }
}
