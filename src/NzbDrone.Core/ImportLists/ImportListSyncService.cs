using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Jobs;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.ThingiProvider.Events;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.ImportLists
{
    public class ImportListSyncService : IExecute<ImportListSyncCommand>, IHandleAsync<ProviderDeletedEvent<IImportList>>
    {
        private readonly IImportListFactory _importListFactory;
        private readonly IImportListStatusService _importListStatusService;
        private readonly IImportListExclusionService _importListExclusionService;
        private readonly IImportListItemService _importListItemService;
        private readonly IFetchAndParseImportList _listFetcherAndParser;
        private readonly ISearchForNewNewspaper _newspaperSearchService;
        private readonly INewspaperService _newspaperService;
        private readonly IAddNewspaperService _addNewspaperService;
        private readonly IConfigService _configService;
        private readonly ITaskManager _taskManager;
        private readonly Logger _logger;

        public ImportListSyncService(IImportListFactory importListFactory,
            IImportListStatusService importListStatusService,
            IImportListExclusionService importListExclusionService,
            IImportListItemService importListItemService,
            IFetchAndParseImportList listFetcherAndParser,
            ISearchForNewNewspaper newspaperSearchService,
            INewspaperService newspaperService,
            IAddNewspaperService addNewspaperService,
            IConfigService configService,
            ITaskManager taskManager,
            Logger logger)
        {
            _importListFactory = importListFactory;
            _importListStatusService = importListStatusService;
            _importListExclusionService = importListExclusionService;
            _importListItemService = importListItemService;
            _listFetcherAndParser = listFetcherAndParser;
            _newspaperSearchService = newspaperSearchService;
            _newspaperService = newspaperService;
            _addNewspaperService = addNewspaperService;
            _configService = configService;
            _taskManager = taskManager;
            _logger = logger;
        }

        private bool AllListsSuccessfulWithAPendingClean()
        {
            var lists = _importListFactory.AutomaticAddEnabled(false);
            var anyRemoved = false;

            foreach (var list in lists)
            {
                var status = _importListStatusService.GetListStatus(list.Definition.Id);

                if (status.DisabledTill.HasValue)
                {
                    // list failed the last time it was synced.
                    return false;
                }

                if (!status.LastInfoSync.HasValue)
                {
                    // list has never been synced.
                    return false;
                }

                anyRemoved |= status.HasRemovedItemSinceLastClean;
            }

            return anyRemoved;
        }

        private void SyncAll()
        {
            if (_importListFactory.AutomaticAddEnabled().Empty())
            {
                _logger.Debug("No import lists with automatic add enabled");

                return;
            }

            _logger.ProgressInfo("Starting Import List Sync");

            var result = _listFetcherAndParser.Fetch();

            var listItems = result.Newspaper.ToList();

            ProcessListItems(listItems);

            RemoveTagsFromNewspaperNotOnLists();

            TryCleanLibrary();
        }

        private void SyncList(ImportListDefinition definition)
        {
            _logger.ProgressInfo("Starting Import List Refresh for List {0}", definition.Name);

            var result = _listFetcherAndParser.FetchSingleList(definition);

            var listItems = result.Newspaper.ToList();

            ProcessListItems(listItems);

            RemoveTagsFromNewspaperNotOnLists();

            TryCleanLibrary();
        }

        private void ProcessListItems(List<ImportListItemInfo> items)
        {
            var newspaperToAdd = new List<Newspaper>();

            if (items.Count == 0)
            {
                _logger.ProgressInfo("No list items to process");

                return;
            }

            _logger.ProgressInfo("Processing {0} list items", items.Count);

            var reportNumber = 1;

            var excludedTvdbIds = _importListExclusionService.All().Select(e => e.TvdbId).ToHashSet();
            var importLists = _importListFactory.All();

            var existingNewspaperIds = _newspaperService.AllNewspaperTvdbIds().ToDictionary(x => x.Value, x => x.Key);
            var pendingNewspaperByTvdbId = new Dictionary<int, Newspaper>();

            var existingNewspaperToUpdate = new Dictionary<int, HashSet<int>>();

            foreach (var item in items)
            {
                _logger.ProgressTrace("Processing list item {0}/{1}", reportNumber, items.Count);

                reportNumber++;

                var importList = importLists.Single(x => x.Id == item.ImportListId);

                if (!importList.EnableAutomaticAdd)
                {
                    continue;
                }

                // Map by IMDb ID if we have it
                if (item.TvdbId <= 0 && item.ImdbId.IsNotNullOrWhiteSpace())
                {
                    var mappedNewspaper = _newspaperSearchService.SearchForNewNewspaperByImdbId(item.ImdbId, importList.Language)
                        .FirstOrDefault();

                    if (mappedNewspaper != null)
                    {
                        item.TvdbId = mappedNewspaper.TvdbId;
                        item.Title = mappedNewspaper?.Title;
                    }
                }

                // Map by TMDb ID if we have it
                if (item.TvdbId <= 0 && item.TmdbId > 0)
                {
                    var mappedNewspaper = _newspaperSearchService.SearchForNewNewspaperByTmdbId(item.TmdbId, importList.Language)
                        .FirstOrDefault();

                    if (mappedNewspaper != null)
                    {
                        item.TvdbId = mappedNewspaper.TvdbId;
                        item.Title = mappedNewspaper?.Title;
                    }
                }

                // Map by AniList ID if we have it
                if (item.TvdbId <= 0 && item.AniListId > 0)
                {
                    var mappedNewspaper = _newspaperSearchService.SearchForNewNewspaperByAniListId(item.AniListId, importList.Language)
                        .FirstOrDefault();

                    if (mappedNewspaper == null)
                    {
                        _logger.Debug("Rejected, unable to find matching TVDB ID for Anilist ID: {0} [{1}]", item.AniListId, item.Title);

                        continue;
                    }

                    item.TvdbId = mappedNewspaper.TvdbId;
                    item.Title = mappedNewspaper.Title;
                }

                // Map by MyAniList ID if we have it
                if (item.TvdbId <= 0 && item.MalId > 0)
                {
                    var mappedNewspaper = _newspaperSearchService.SearchForNewNewspaperByMyAnimeListId(item.MalId, importList.Language)
                        .FirstOrDefault();

                    if (mappedNewspaper == null)
                    {
                        _logger.Debug("Rejected, unable to find matching TVDB ID for MAL ID: {0} [{1}]", item.MalId, item.Title);

                        continue;
                    }

                    item.TvdbId = mappedNewspaper.TvdbId;
                    item.Title = mappedNewspaper.Title;
                }

                if (item.TvdbId == 0)
                {
                    _logger.Debug("[{0}] Rejected, unable to find TVDB ID", item.Title);
                    continue;
                }

                // Check to see if newspaper excluded
                if (excludedTvdbIds.Contains(item.TvdbId))
                {
                    _logger.Debug("{0} [{1}] Rejected due to list exclusion", item.TvdbId, item.Title);
                    continue;
                }

                // Break if Newspaper Exists in DB, if it exists, update the tags with the tags in the import list and move to the next item
                if (existingNewspaperIds.TryGetValue(item.TvdbId, out var existingNewspaperId))
                {
                    QueueTagsOnPendingNewspaper(importList, existingNewspaperToUpdate, existingNewspaperId);

                    _logger.Debug("{0} [{1}] Rejected, newspaper exists in database", item.TvdbId, item.Title);
                    continue;
                }

                // Append Newspaper if not already in DB or already on add list
                if (!pendingNewspaperByTvdbId.TryGetValue(item.TvdbId, out var pendingNewspaper))
                {
                    var monitored = importList.ShouldMonitor != MonitorTypes.None;

                    pendingNewspaper = new Newspaper
                    {
                        TvdbId = item.TvdbId,
                        Title = item.Title,
                        Year = item.Year,
                        Monitored = monitored,
                        MonitorNewItems = importList.MonitorNewItems,
                        RootFolderPath = importList.RootFolderPath,
                        QualityProfileId = importList.QualityProfileId,
                        NewspaperType = importList.NewspaperType,
                        SeasonType = SeasonType.Official,
                        Language = importList.Language,
                        SeasonFolder = importList.SeasonFolder,
                        Seasons = item.Seasons,
                        Tags = new HashSet<int>(importList.Tags),
                        AddOptions = new AddNewspaperOptions
                        {
                            SearchForMissingIssues = importList.SearchForMissingIssues,

                            // If seasons are provided use them for syncing monitored status, otherwise use the list setting.
                            Monitor = item.Seasons.Any() ? MonitorTypes.Skip : importList.ShouldMonitor
                        }
                    };

                    pendingNewspaperByTvdbId.Add(item.TvdbId, pendingNewspaper);
                    newspaperToAdd.Add(pendingNewspaper);
                }
                else
                {
                    // Add the tags for the current import list to the existing queued newspaper.
                    foreach (var tag in importList.Tags)
                    {
                        pendingNewspaper.Tags.Add(tag);
                    }
                }
            }

            _addNewspaperService.AddNewspaper(newspaperToAdd, true);
            UpdateTagsOnPendingNewspaper(existingNewspaperToUpdate);

            _logger.ProgressInfo("Import List Sync Completed. Items found: {0}, Newspaper added: {1}", items.Count, newspaperToAdd.Count);
        }

        private void QueueTagsOnPendingNewspaper(ImportListDefinition importList, Dictionary<int, HashSet<int>> existingNewspaperToUpdate, int existingNewspaperId)
        {
            if (importList.TagExisting == TagExistingType.None || importList.Tags.Count == 0)
            {
                return;
            }

            if (existingNewspaperToUpdate.TryGetValue(existingNewspaperId, out var tagsToAdd))
            {
                foreach (var importListTag in importList.Tags)
                {
                    tagsToAdd.Add(importListTag);
                }
            }
            else
            {
                existingNewspaperToUpdate.Add(existingNewspaperId, new HashSet<int>(importList.Tags));
            }
        }

        private void UpdateTagsOnPendingNewspaper(Dictionary<int, HashSet<int>> existingNewspaperToUpdate)
        {
            if (existingNewspaperToUpdate.Count == 0)
            {
                return;
            }

            var possibleNewspaperToUpdate = _newspaperService.GetNewspaper(existingNewspaperToUpdate.Keys);
            var newspaperWithUpdatedTags = new List<Newspaper>();

            foreach (var newspaper in possibleNewspaperToUpdate)
            {
                var tags = existingNewspaperToUpdate[newspaper.Id];
                var currentTagsCount = newspaper.Tags.Count;

                foreach (var tag in tags)
                {
                    newspaper.Tags.Add(tag);
                }

                if (currentTagsCount != newspaper.Tags.Count)
                {
                    _logger.Debug("{0} [{1}] tagged existing newspaper", newspaper.TvdbId, newspaper.Title);
                    newspaperWithUpdatedTags.Add(newspaper);
                }
            }

            _newspaperService.UpdateTags(newspaperWithUpdatedTags);
        }

        private void RemoveTagsFromNewspaperNotOnLists()
        {
            var importLists = _importListFactory.All().Where(l => l.EnableAutomaticAdd).ToList();

            var tagsToSync = importLists
                .Where(l => l.TagExisting == TagExistingType.Sync)
                .SelectMany(l => l.Tags)
                .ToHashSet();

            if (tagsToSync.Empty())
            {
                return;
            }

            var listsByTag = tagsToSync.ToDictionary(t => t, t => importLists.Where(l => l.Tags.Contains(t)).ToList());

            tagsToSync.RemoveWhere(tag =>
            {
                var unsyncedList = listsByTag[tag].FirstOrDefault(l => !HasSyncedSuccessfully(l.Id));

                if (unsyncedList != null)
                {
                    _logger.Debug("Not removing tag {0}, import list {1} has not synced successfully", tag, unsyncedList.Name);
                    return true;
                }

                return false;
            });

            if (tagsToSync.Empty())
            {
                return;
            }

            var itemsByList = _importListItemService.GetAllForLists(importLists.Select(l => l.Id).ToList())
                .GroupBy(i => i.ImportListId)
                .ToDictionary(g => g.Key, g => new ListItemIds(g));

            var newspaperWithUpdatedTags = new List<Newspaper>();

            foreach (var newspaper in _newspaperService.GetAllNewspaper())
            {
                var tagsToRemove = newspaper.Tags
                    .Where(tag => tagsToSync.Contains(tag) &&
                                  !listsByTag[tag].Any(l => itemsByList.TryGetValue(l.Id, out var items) && items.Contains(newspaper)))
                    .ToList();

                if (tagsToRemove.Empty())
                {
                    continue;
                }

                newspaper.Tags.ExceptWith(tagsToRemove);

                _logger.Debug("{0} [{1}] no longer on import lists, removed tags", newspaper.TvdbId, newspaper.Title);
                newspaperWithUpdatedTags.Add(newspaper);
            }

            _newspaperService.UpdateTags(newspaperWithUpdatedTags);
        }

        private bool HasSyncedSuccessfully(int importListId)
        {
            var status = _importListStatusService.GetListStatus(importListId);

            return !status.DisabledTill.HasValue && status.LastInfoSync.HasValue;
        }

        private class ListItemIds
        {
            private readonly HashSet<int> _tvdbIds;
            private readonly HashSet<string> _imdbIds;
            private readonly HashSet<int> _tmdbIds;
            private readonly HashSet<int> _malIds;
            private readonly HashSet<int> _aniListIds;

            public ListItemIds(IEnumerable<ImportListItemInfo> listItems)
            {
                var items = listItems.ToList();

                _tvdbIds = items.Select(l => l.TvdbId).ToHashSet();
                _imdbIds = items.Where(l => l.ImdbId.IsNotNullOrWhiteSpace()).Select(l => l.ImdbId).ToHashSet();
                _tmdbIds = items.Select(l => l.TmdbId).ToHashSet();
                _malIds = items.Select(l => l.MalId).ToHashSet();
                _aniListIds = items.Select(l => l.AniListId).ToHashSet();
            }

            public bool Contains(Newspaper newspaper)
            {
                return _tvdbIds.Contains(newspaper.TvdbId) ||
                       (newspaper.ImdbId.IsNotNullOrWhiteSpace() && _imdbIds.Contains(newspaper.ImdbId)) ||
                       _tmdbIds.Contains(newspaper.TmdbId) ||
                       newspaper.MalIds.Overlaps(_malIds) ||
                       newspaper.AniListIds.Overlaps(_aniListIds);
            }
        }

        public void Execute(ImportListSyncCommand message)
        {
            if (message.DefinitionId.HasValue)
            {
                SyncList(_importListFactory.Get(message.DefinitionId.Value));
            }
            else
            {
                SyncAll();
            }
        }

        private void TryCleanLibrary()
        {
            if (_configService.ListSyncLevel == ListSyncLevelType.Disabled)
            {
                return;
            }

            if (AllListsSuccessfulWithAPendingClean())
            {
                CleanLibrary();
            }
        }

        private void CleanLibrary()
        {
            if (_configService.ListSyncLevel == ListSyncLevelType.Disabled)
            {
                return;
            }

            var newspaperToUpdate = new List<Newspaper>();
            var newspaperInLibrary = _newspaperService.GetAllNewspaper();
            var allListItems = new ListItemIds(_importListItemService.All());

            foreach (var newspaper in newspaperInLibrary)
            {
                if (!allListItems.Contains(newspaper))
                {
                    switch (_configService.ListSyncLevel)
                    {
                        case ListSyncLevelType.LogOnly:
                            _logger.Info("{0} was in your library, but not found in your lists --> You might want to unmonitor or remove it", newspaper);
                            break;
                        case ListSyncLevelType.KeepAndUnmonitor when newspaper.Monitored:
                            _logger.Info("{0} was in your library, but not found in your lists --> Keeping in library but unmonitoring it", newspaper);
                            newspaper.Monitored = false;
                            newspaperToUpdate.Add(newspaper);
                            break;
                        case ListSyncLevelType.KeepAndTag when !newspaper.Tags.Contains(_configService.ListSyncTag):
                            _logger.Info("{0} was in your library, but not found in your lists --> Keeping in library but tagging it", newspaper);
                            newspaper.Tags.Add(_configService.ListSyncTag);
                            newspaperToUpdate.Add(newspaper);
                            break;
                        default:
                            break;
                    }
                }
            }

            _newspaperService.UpdateNewspaper(newspaperToUpdate, false);
            _importListStatusService.MarkListsAsCleaned();
        }

        public void HandleAsync(ProviderDeletedEvent<IImportList> message)
        {
            TryCleanLibrary();
        }
    }
}
