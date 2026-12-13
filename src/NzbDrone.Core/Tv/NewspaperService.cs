using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface INewspaperService
    {
        Newspaper GetNewspaper(int newspaperId);
        List<Newspaper> GetNewspaper(IEnumerable<int> newspaperIds);
        List<Newspaper> FindNewspaper(IEnumerable<int> newspaperIds);
        Newspaper AddNewspaper(Newspaper newNewspaper);
        List<Newspaper> AddNewspaper(List<Newspaper> newNewspaper);
        Newspaper FindByTvdbId(int tvdbId);
        List<Newspaper> FindByTvRageId(int tvRageId);
        List<Newspaper> FindByImdbId(string imdbId);
        List<Newspaper> FindByTmdbId(int tmdbId);
        List<Newspaper> FindAllByTitle(string title);
        List<Newspaper> FindAllByTitle(string title, int year);
        Newspaper FindByTitleInexact(string title);
        Newspaper FindByPath(string path);
        void DeleteNewspaper(List<int> newspaperIds, bool deleteFiles, bool addImportListExclusion);
        List<Newspaper> GetAllNewspaper();
        List<Newspaper> GetNewspaperByStatus(NewspaperStatusType status);
        Dictionary<int, int> AllNewspaperTvdbIds();
        Dictionary<int, string> GetAllNewspaperPaths();
        Dictionary<int, List<int>> GetAllNewspaperTags();
        List<Newspaper> AllForTag(int tagId);
        Dictionary<int, int> GetAllNewspaperQualityProfiles();
        Newspaper UpdateNewspaper(Newspaper newspaper, bool updateIssuesToMatchSeason = true, bool publishUpdatedEvent = true);
        List<Newspaper> UpdateNewspaper(List<Newspaper> newspaper, bool moveFiles);
        Newspaper UpdateNewspaper(Newspaper newspaper, string sourcePath, string destinationPath, bool moveFiles);
        bool NewspaperPathExists(string folder);
        void RemoveAddOptions(Newspaper newspaper);
        bool UpdateAutoTaggingTags(Newspaper newspaper);
        void UpdateTags(List<Newspaper> newspaper);
    }

    public class NewspaperService : INewspaperService, IHandle<ApplicationStartedEvent>
    {
        private readonly INewspaperRepository _newspaperRepository;
        private readonly IEventAggregator _eventAggregator;
        private readonly IIssueService _issueService;
        private readonly IBuildNewspaperPaths _newspaperPathBuilder;
        private readonly IAutoTaggingService _autoTaggingService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public NewspaperService(INewspaperRepository newspaperRepository,
                             IEventAggregator eventAggregator,
                             IIssueService issueService,
                             IBuildNewspaperPaths newspaperPathBuilder,
                             IAutoTaggingService autoTaggingService,
                             IManageCommandQueue commandQueueManager,
                             Logger logger)
        {
            _newspaperRepository = newspaperRepository;
            _eventAggregator = eventAggregator;
            _issueService = issueService;
            _newspaperPathBuilder = newspaperPathBuilder;
            _autoTaggingService = autoTaggingService;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        public Newspaper GetNewspaper(int newspaperId)
        {
            return _newspaperRepository.Get(newspaperId);
        }

        public List<Newspaper> GetNewspaper(IEnumerable<int> newspaperIds)
        {
            return _newspaperRepository.Get(newspaperIds).ToList();
        }

        public List<Newspaper> FindNewspaper(IEnumerable<int> newspaperIds)
        {
            return _newspaperRepository.FindByIds(newspaperIds.ToList());
        }

        public Newspaper AddNewspaper(Newspaper newNewspaper)
        {
            _newspaperRepository.Insert(newNewspaper);
            _eventAggregator.PublishEvent(new NewspaperAddedEvent(GetNewspaper(newNewspaper.Id)));

            return newNewspaper;
        }

        public List<Newspaper> AddNewspaper(List<Newspaper> newNewspaper)
        {
            _newspaperRepository.InsertMany(newNewspaper);
            _eventAggregator.PublishEvent(new NewspaperImportedEvent(newNewspaper.Select(s => s.Id).ToList()));

            return newNewspaper;
        }

        public Newspaper FindByTvdbId(int tvRageId)
        {
            return _newspaperRepository.FindByTvdbId(tvRageId);
        }

        public List<Newspaper> FindByTvRageId(int tvRageId)
        {
            return _newspaperRepository.FindByTvRageId(tvRageId);
        }

        public List<Newspaper> FindByImdbId(string imdbId)
        {
            return _newspaperRepository.FindByImdbId(imdbId);
        }

        public List<Newspaper> FindByTmdbId(int tmdbId)
        {
            return _newspaperRepository.FindByTmdbId(tmdbId);
        }

        public List<Newspaper> FindAllByTitle(string title)
        {
            return _newspaperRepository.FindAllByTitle(title.CleanNewspaperTitle());
        }

        public Newspaper FindByTitleInexact(string title)
        {
            // find any newspaper clean title within the provided release title
            var cleanTitle = title.CleanNewspaperTitle();
            var list = _newspaperRepository.FindByTitleInexact(cleanTitle);
            if (!list.Any())
            {
                // no newspaper matched
                return null;
            }

            if (list.Count == 1)
            {
                // return the first newspaper if there is only one
                return list.Single();
            }

            // build ordered list of newspaper by position in the search string
            var query =
                list.SelectMany(newspaper => new[] { newspaper.CleanTitle, newspaper.CleanOriginalTitle }
                        .Where(t => t.IsNotNullOrWhiteSpace())
                        .Select(t => new
                        {
                            position = cleanTitle.IndexOf(t, StringComparison.Ordinal),
                            length = t.Length,
                            newspaper = newspaper
                        }))
                    .Where(s => s.position >= 0)
                    .ToList()
                    .OrderBy(s => s.position)
                    .ThenByDescending(s => s.length)
                    .ToList();

            // get the leftmost newspaper that is the longest
            // newspaper are usually the first thing in release title, so we select the leftmost and longest match
            var match = query.First().newspaper;

            if (query.Skip(1).Any(s => s.position == query[0].position && s.length == query[0].length && s.newspaper != match))
            {
                _logger.Debug("Multiple newspaper equally match title {0}, unable to select one", title);
                return null;
            }

            _logger.Debug("Multiple newspaper matched {0} from title {1}", match.Title, title);
            foreach (var entry in list)
            {
                _logger.Debug("Multiple newspaper match candidate: {0} cleantitle: {1}", entry.Title, entry.CleanTitle);
            }

            return match;
        }

        public Newspaper FindByPath(string path)
        {
            return _newspaperRepository.FindByPath(path);
        }

        public List<Newspaper> FindAllByTitle(string title, int year)
        {
            return _newspaperRepository.FindAllByTitle(title.CleanNewspaperTitle(), year);
        }

        public void DeleteNewspaper(List<int> newspaperIds, bool deleteFiles, bool addImportListExclusion)
        {
            var newspaper = _newspaperRepository.Get(newspaperIds).ToList();
            _newspaperRepository.DeleteMany(newspaperIds);
            _eventAggregator.PublishEvent(new NewspaperDeletedEvent(newspaper, deleteFiles, addImportListExclusion));
        }

        public List<Newspaper> GetAllNewspaper()
        {
            return _newspaperRepository.All().ToList();
        }

        public List<Newspaper> GetNewspaperByStatus(NewspaperStatusType status)
        {
            return _newspaperRepository.FindByStatus(status);
        }

        public Dictionary<int, int> AllNewspaperTvdbIds()
        {
            return _newspaperRepository.AllNewspaperTvdbIds();
        }

        public Dictionary<int, string> GetAllNewspaperPaths()
        {
            return _newspaperRepository.AllNewspaperPaths();
        }

        public Dictionary<int, List<int>> GetAllNewspaperTags()
        {
            return _newspaperRepository.AllNewspaperTags();
        }

        public Dictionary<int, int> GetAllNewspaperQualityProfiles()
        {
            return _newspaperRepository.AllNewspaperQualityProfiles();
        }

        public List<Newspaper> AllForTag(int tagId)
        {
            return GetAllNewspaper().Where(s => s.Tags.Contains(tagId))
                                 .ToList();
        }

        // updateIssuesToMatchSeason is an override for IssueMonitoredService to use so a change via Season pass doesn't get nuked by the seasons loop.
        // TODO: Remove when seasons are split from newspaper (or we come up with a better way to address this)
        public Newspaper UpdateNewspaper(Newspaper newspaper, bool updateIssuesToMatchSeason = true, bool publishUpdatedEvent = true)
        {
            var storedNewspaper = GetNewspaper(newspaper.Id);

            var issueMonitoredChanged = false;

            if (updateIssuesToMatchSeason)
            {
                foreach (var season in newspaper.Seasons)
                {
                    var storedSeason = storedNewspaper.Seasons.FirstOrDefault(s => s.SeasonNumber == season.SeasonNumber);

                    if (storedSeason != null && season.Monitored != storedSeason.Monitored)
                    {
                        _issueService.SetIssueMonitoredBySeason(newspaper.Id, season.SeasonNumber, season.Monitored);
                        issueMonitoredChanged = true;
                    }
                }
            }

            // Never update AddOptions when updating a newspaper, keep it the same as the existing stored newspaper.
            newspaper.AddOptions = storedNewspaper.AddOptions;
            UpdateAutoTaggingTags(newspaper);

            var updatedNewspaper = _newspaperRepository.Update(newspaper);
            if (publishUpdatedEvent)
            {
                _eventAggregator.PublishEvent(new NewspaperEditedEvent(updatedNewspaper, storedNewspaper, issueMonitoredChanged));
            }

            return updatedNewspaper;
        }

        public List<Newspaper> UpdateNewspaper(List<Newspaper> newspaper, bool moveFiles)
        {
            _logger.Debug("Updating {0} newspaper", newspaper.Count);

            var pendingMoveNewspaperIds = GetNewspaperIdsWithPendingMove();
            var moveQueue = new List<BulkMoveNewspaper>();
            string destinationRootFolder = null;

            foreach (var s in newspaper)
            {
                _logger.Trace("Updating: {0}", s.Title);

                if (!s.RootFolderPath.IsNullOrWhiteSpace())
                {
                    if (pendingMoveNewspaperIds.Contains(s.Id))
                    {
                        _logger.Warn("Newspaper '{0}' is already being moved from {1} to {2}, skipping path update.", s.Title, s.Path, s.PendingPath);
                    }
                    else
                    {
                        var updatedPath = _newspaperPathBuilder.BuildPath(s, !moveFiles);

                        if (moveFiles)
                        {
                            s.PendingPath = updatedPath;
                            moveQueue.Add(new BulkMoveNewspaper { NewspaperId = s.Id, SourcePath = s.Path });
                            destinationRootFolder = s.RootFolderPath;

                            _logger.Trace("Path for '{0}' will be updated from {1} to {2} after files are moved successfully", s.Title, s.Path, updatedPath);
                        }
                        else
                        {
                            s.Path = updatedPath;
                            s.PendingPath = null;

                            _logger.Trace("Changing path for {0} to {1}", s.Title, s.Path);
                        }
                    }
                }
                else
                {
                    _logger.Trace("Not changing path for: {0}", s.Title);
                }

                UpdateAutoTaggingTags(s);
            }

            _newspaperRepository.UpdateMany(newspaper);
            _logger.Debug("{0} newspaper updated", newspaper.Count);
            _eventAggregator.PublishEvent(new NewspaperBulkEditedEvent(newspaper));

            if (moveQueue.Any())
            {
                _commandQueueManager.Push(new BulkMoveNewspaperCommand
                {
                    DestinationRootFolder = destinationRootFolder,
                    Newspaper = moveQueue
                });
            }

            return newspaper;
        }

        public Newspaper UpdateNewspaper(Newspaper newspaper, string sourcePath, string destinationPath, bool moveFiles)
        {
            var queueMove = false;

            if (GetNewspaperIdsWithPendingMove().Contains(newspaper.Id))
            {
                newspaper.Path = sourcePath;

                _logger.Warn("Newspaper '{0}' is already being moved from {1} to {2}, skipping path update.", newspaper.Title, newspaper.Path, newspaper.PendingPath);
            }
            else if (moveFiles)
            {
                newspaper.Path = sourcePath;
                newspaper.PendingPath = destinationPath;
                queueMove = true;

                _logger.Trace("Path for '{0}' will be updated from {1} to {2} after files are moved successfully", newspaper.Title, newspaper.Path, destinationPath);
            }
            else
            {
                newspaper.Path = destinationPath;
                newspaper.PendingPath = null;

                _logger.Trace("Changing path for {0} to {1}", newspaper.Title, newspaper.Path);
            }

            var updatedNewspaper = UpdateNewspaper(newspaper, true, true);

            if (queueMove)
            {
                _commandQueueManager.Push(new MoveNewspaperCommand
                {
                    NewspaperId = newspaper.Id,
                    SourcePath = sourcePath,
                    DestinationPath = destinationPath
                },
                    trigger: CommandTrigger.Manual);
            }

            return updatedNewspaper;
        }

        private HashSet<int> GetNewspaperIdsWithPendingMove()
        {
            var newspaperIds = new HashSet<int>();

            foreach (var command in _commandQueueManager.All())
            {
                if (command.Status is not (CommandStatus.Queued or CommandStatus.Started))
                {
                    continue;
                }

                if (command.Body is MoveNewspaperCommand moveCommand)
                {
                    newspaperIds.Add(moveCommand.NewspaperId);
                }
                else if (command.Body is BulkMoveNewspaperCommand bulkCommand)
                {
                    foreach (var m in bulkCommand.Newspaper)
                    {
                        newspaperIds.Add(m.NewspaperId);
                    }
                }
            }

            return newspaperIds;
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(ApplicationStartedEvent message)
        {
            ClearStalePendingPaths();
        }

        private void ClearStalePendingPaths()
        {
            var newspaperWithPendingPath = _newspaperRepository.All()
                .Where(s => s.PendingPath.IsNotNullOrWhiteSpace())
                .ToList();

            if (newspaperWithPendingPath.Empty())
            {
                return;
            }

            var pendingMoveNewspaperIds = GetNewspaperIdsWithPendingMove();
            var staleNewspaper = newspaperWithPendingPath.Where(s => !pendingMoveNewspaperIds.Contains(s.Id)).ToList();

            if (staleNewspaper.Empty())
            {
                return;
            }

            foreach (var newspaper in staleNewspaper)
            {
                _logger.Warn("Newspaper '{0}' has a stale PendingPath ({1}) left over from an interrupted move, clearing it.", newspaper.Title, newspaper.PendingPath);
                newspaper.PendingPath = null;
            }

            _newspaperRepository.SetFields(staleNewspaper, s => s.PendingPath);
        }

        public bool NewspaperPathExists(string folder)
        {
            return _newspaperRepository.NewspaperPathExists(folder);
        }

        public void RemoveAddOptions(Newspaper newspaper)
        {
            _newspaperRepository.SetFields(newspaper, s => s.AddOptions);
        }

        public bool UpdateAutoTaggingTags(Newspaper newspaper)
        {
            _logger.Trace("Updating tags for {0}", newspaper);

            var tagsAdded = new HashSet<int>();
            var tagsRemoved = new HashSet<int>();
            var changes = _autoTaggingService.GetTagChanges(newspaper);

            foreach (var tag in changes.TagsToRemove)
            {
                if (newspaper.Tags.Contains(tag))
                {
                    newspaper.Tags.Remove(tag);
                    tagsRemoved.Add(tag);
                }
            }

            foreach (var tag in changes.TagsToAdd)
            {
                if (!newspaper.Tags.Contains(tag))
                {
                    newspaper.Tags.Add(tag);
                    tagsAdded.Add(tag);
                }
            }

            if (tagsAdded.Any() || tagsRemoved.Any())
            {
                _logger.Debug("Updated tags for '{0}'. Added: {1}, Removed: {2}", newspaper.Title, tagsAdded.Count, tagsRemoved.Count);

                return true;
            }

            _logger.Debug("Tags not updated for '{0}'", newspaper.Title);

            return false;
        }

        public void UpdateTags(List<Newspaper> newspaper)
        {
            if (newspaper.Count == 0)
            {
                return;
            }

            _newspaperRepository.SetFields(newspaper, s => s.Tags);
            _eventAggregator.PublishEvent(new NewspaperBulkEditedEvent(newspaper));
        }
    }
}
