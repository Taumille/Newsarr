import { useQueryClient } from '@tanstack/react-query';
import moment from 'moment-timezone';
import { useCallback, useMemo } from 'react';
import { FilterBuilderTag } from 'Components/Filter/Builder/FilterBuilderRowValue';
import { Filter, FilterBuilderProp } from 'Filters/Filter';
import { useCustomFiltersList } from 'Filters/useCustomFilters';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import {
  filterBuilderTypes,
  filterBuilderValueTypes,
  sortDirections,
} from 'Helpers/Props';
import { FilterType } from 'Helpers/Props/filterTypes';
import getFilterTypePredicate from 'Helpers/Props/getFilterTypePredicate';
import { SortDirection } from 'Helpers/Props/sortDirections';
import sortByProp from 'Utilities/Array/sortByProp';
import dateFilterPredicate from 'Utilities/Date/dateFilterPredicate';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import translate from 'Utilities/String/translate';
import Newspaper, { Season, Statistics } from './Newspaper';
import { useNewspaperOptions } from './newspaperOptionsStore';

export const FILTERS: Filter[] = [
  {
    key: 'all',
    label: () => translate('All'),
    filters: [],
  },
  {
    key: 'monitored',
    label: () => translate('MonitoredOnly'),
    filters: [
      {
        key: 'monitored',
        value: [true],
        type: 'equal',
      },
    ],
  },
  {
    key: 'unmonitored',
    label: () => translate('UnmonitoredOnly'),
    filters: [
      {
        key: 'monitored',
        value: [false],
        type: 'equal',
      },
    ],
  },
  {
    key: 'continuing',
    label: () => translate('ContinuingOnly'),
    filters: [
      {
        key: 'status',
        value: 'continuing',
        type: 'equal',
      },
    ],
  },
  {
    key: 'ended',
    label: () => translate('EndedOnly'),
    filters: [
      {
        key: 'status',
        value: 'ended',
        type: 'equal',
      },
    ],
  },
  {
    key: 'missing',
    label: () => translate('MissingIssues'),
    filters: [
      {
        key: 'missing',
        value: [true],
        type: 'equal',
      },
    ],
  },
];

const SORT_PREDICATES = {
  status: (item: Newspaper, _: SortDirection) => {
    let result = 0;

    if (item.monitored) {
      result += 2;
    }

    if (item.status === 'continuing') {
      result++;
    }

    return result;
  },

  sizeOnDisk: (item: Newspaper, _: SortDirection) => {
    return item.statistics?.sizeOnDisk ?? 0;
  },

  averageSizePerIssue: (item: Newspaper, _: SortDirection) => {
    const issueFileCount = item.statistics?.issueFileCount ?? 0;

    return issueFileCount > 0
      ? (item.statistics?.sizeOnDisk ?? 0) / issueFileCount
      : 0;
  },

  network: (item: Newspaper, _: SortDirection) => {
    const { network } = item;

    return network?.toLowerCase() ?? '';
  },

  nextAiring: (item: Newspaper, direction: SortDirection) => {
    const { nextAiring } = item;

    if (nextAiring) {
      return moment(nextAiring).unix();
    }

    return direction === sortDirections.DESCENDING ? 0 : Number.MAX_VALUE;
  },

  previousAiring: (item: Newspaper, direction: SortDirection) => {
    const { previousAiring } = item;

    if (previousAiring) {
      return moment(previousAiring).unix();
    }

    return direction === sortDirections.DESCENDING
      ? Number.MAX_VALUE * -1
      : Number.MAX_VALUE;
  },

  issueProgress: (item: Newspaper, _: SortDirection) => {
    const statistics = item.statistics;

    const issueCount = statistics?.issueCount ?? 0;
    const issueFileCount = statistics?.issueFileCount ?? 0;

    const progress = issueCount
      ? (issueFileCount / issueCount) * 100
      : 100;

    return progress + issueCount / 1000000;
  },

  issueCount: (item: Newspaper, _: SortDirection) => {
    return item.statistics?.totalIssueCount ?? 0;
  },

  seasonCount: (item: Newspaper, _: SortDirection) => {
    return item.statistics?.seasonCount ?? 0;
  },

  originalLanguage: (item: Newspaper, _: SortDirection) => {
    const { originalLanguage } = item;

    return originalLanguage?.name ?? '';
  },

  language: (item: Newspaper, _: SortDirection) => {
    const { language } = item;

    return language?.name ?? '';
  },

  seasonType: (item: Newspaper, _: SortDirection) => {
    const { seasonType, seasonTypes } = item;

    return seasonTypes?.find((s) => s.type === seasonType)?.name ?? seasonType;
  },

  ratings: (item: Newspaper, _: SortDirection) => {
    const { ratings } = item;

    return ratings.value ?? 0;
  },

  monitorNewItems: (item: Newspaper, _: SortDirection) => {
    return item.monitorNewItems === 'all' ? 1 : 0;
  },
} as const;

const FILTER_PREDICATES = {
  issueProgress: (item: Newspaper, filterValue: number, type: FilterType) => {
    const { statistics } = item;
    const issueCount = statistics?.issueCount ?? 0;
    const issueFileCount = statistics?.issueFileCount ?? 0;

    const progress = issueCount
      ? (issueFileCount / issueCount) * 100
      : 100;

    const predicate = getFilterTypePredicate(type);
    return predicate(progress, filterValue);
  },

  missing: (item: Newspaper, _filterValue: boolean, _: FilterType) => {
    const { statistics } = item;
    const issueCount = statistics?.issueCount ?? 0;
    const issueFileCount = statistics?.issueFileCount ?? 0;
    return issueCount - issueFileCount > 0;
  },

  nextAiring: (
    item: Newspaper,
    filterValue: string | { time: string; value: number },
    type: FilterType
  ) => {
    return dateFilterPredicate(item.nextAiring, filterValue, type);
  },

  previousAiring: (
    item: Newspaper,
    filterValue: string | { time: string; value: number },
    type: FilterType
  ) => {
    return dateFilterPredicate(item.previousAiring, filterValue, type);
  },

  added: (
    item: Newspaper,
    filterValue: string | { time: string; value: number },
    type: FilterType
  ) => {
    return dateFilterPredicate(item.added, filterValue, type);
  },

  ratings: (item: Newspaper, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const value = item.ratings.value ?? 0;
    return predicate(value * 10, filterValue);
  },

  ratingVotes: (item: Newspaper, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const votes = item.ratings.votes ?? 0;
    return predicate(votes, filterValue);
  },

  originalLanguage: (item: Newspaper, filterValue: string, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const languageName = item.originalLanguage?.name ?? '';
    return predicate(languageName, filterValue);
  },

  releaseGroups: (item: Newspaper, filterValue: string[], type: FilterType) => {
    const releaseGroups = item.statistics?.releaseGroups ?? [];
    const predicate = getFilterTypePredicate(type);
    return predicate(releaseGroups, filterValue);
  },

  releaseTypes: (item: Newspaper, filterValue: string[], type: FilterType) => {
    const releaseTypes = item.statistics?.releaseTypes ?? [];
    const predicate = getFilterTypePredicate(type);
    return predicate(releaseTypes, filterValue);
  },

  issueFileQualities: (
    item: Newspaper,
    filterValue: number[],
    type: FilterType
  ) => {
    const issueFileQualities = (
      item.statistics?.issueFileQualities ?? []
    ).map((q) => q.id);
    const predicate = getFilterTypePredicate(type);
    return predicate(issueFileQualities, filterValue);
  },

  seasonCount: (item: Newspaper, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const seasonCount = item.statistics?.seasonCount ?? 0;
    return predicate(seasonCount, filterValue);
  },

  sizeOnDisk: (item: Newspaper, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const sizeOnDisk = item.statistics?.sizeOnDisk ?? 0;
    return predicate(sizeOnDisk, filterValue);
  },

  averageSizePerIssue: (
    item: Newspaper,
    filterValue: number,
    type: FilterType
  ) => {
    const predicate = getFilterTypePredicate(type);
    const issueFileCount = item.statistics?.issueFileCount ?? 0;
    const averageSize =
      issueFileCount > 0
        ? (item.statistics?.sizeOnDisk ?? 0) / issueFileCount
        : 0;
    return predicate(averageSize, filterValue);
  },

  hasMissingSeason: (item: Newspaper, filterValue: boolean, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const { seasons = [] } = item;

    const hasMissingSeason = seasons.some((season) => {
      const { seasonNumber } = season;
      const statistics = season.statistics;
      const issueFileCount = statistics?.issueFileCount ?? 0;
      const issueCount = statistics?.issueCount ?? 0;
      const totalIssueCount = statistics?.totalIssueCount ?? 0;

      return (
        seasonNumber > 0 &&
        totalIssueCount > 0 &&
        issueCount === totalIssueCount &&
        issueFileCount === 0
      );
    });

    return predicate(hasMissingSeason, filterValue);
  },

  seasonsMonitoredStatus: (
    item: Newspaper,
    filterValue: string,
    type: FilterType
  ) => {
    const predicate = getFilterTypePredicate(type);
    const { seasons = [] } = item;

    const { monitoredCount, unmonitoredCount } = seasons.reduce(
      (acc, { seasonNumber, monitored }) => {
        if (seasonNumber <= 0) {
          return acc;
        }

        if (monitored) {
          acc.monitoredCount++;
        } else {
          acc.unmonitoredCount++;
        }

        return acc;
      },
      { monitoredCount: 0, unmonitoredCount: 0 }
    );

    let seasonsMonitoredStatus = 'partial';

    if (monitoredCount === 0) {
      seasonsMonitoredStatus = 'none';
    } else if (unmonitoredCount === 0) {
      seasonsMonitoredStatus = 'all';
    }

    return predicate(seasonsMonitoredStatus, filterValue);
  },

  issuesMonitoredStatus: (
    item: Newspaper,
    filterValue: string,
    type: FilterType
  ) => {
    const predicate = getFilterTypePredicate(type);
    const { seasons, statistics = {} as Statistics } = item;
    const { monitoredIssueCount = 0, totalIssueCount = 0 } = statistics;
    const specials = seasons?.find((s) => s.seasonNumber === 0);

    // The monitored count and total count include specials, but those areskipped
    // for seasons monitored status so we should to exclude them here too.

    const monitoredCount =
      monitoredIssueCount -
      (specials?.statistics?.monitoredIssueCount ?? 0);

    const totalCount =
      totalIssueCount - (specials?.statistics?.totalIssueCount ?? 0);

    let issuesMonitoredStatus = 'partial';

    if (monitoredCount === 0) {
      issuesMonitoredStatus = 'none';
    } else if (totalCount - monitoredCount === 0) {
      issuesMonitoredStatus = 'all';
    }

    return predicate(issuesMonitoredStatus, filterValue);
  },
} as const;

export const FILTER_BUILDER: FilterBuilderProp<Newspaper>[] = [
  {
    name: 'monitored',
    label: () => translate('Monitored'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.BOOL,
  },
  {
    name: 'status',
    label: () => translate('Status'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.SERIES_STATUS,
  },
  {
    name: 'newspaperType',
    label: () => translate('Type'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.SERIES_TYPES,
  },
  {
    name: 'title',
    label: () => translate('Title'),
    type: filterBuilderTypes.STRING,
  },
  {
    name: 'network',
    label: () => translate('Network'),
    type: filterBuilderTypes.ARRAY,
    optionsSelector: function (items: ReadonlyArray<Newspaper>) {
      const tagList = items.reduce<FilterBuilderTag<string, string>[]>(
        (acc, newspaper) => {
          if (newspaper.network) {
            acc.push({
              id: newspaper.network,
              name: newspaper.network,
            });
          }

          return acc;
        },
        []
      );

      return tagList.sort(sortByProp('name'));
    },
  },
  {
    name: 'qualityProfileId',
    label: () => translate('QualityProfile'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.QUALITY_PROFILE,
  },
  {
    name: 'nextAiring',
    label: () => translate('NextAiring'),
    type: filterBuilderTypes.DATE,
    valueType: filterBuilderValueTypes.DATE,
  },
  {
    name: 'previousAiring',
    label: () => translate('PreviousAiring'),
    type: filterBuilderTypes.DATE,
    valueType: filterBuilderValueTypes.DATE,
  },
  {
    name: 'added',
    label: () => translate('Added'),
    type: filterBuilderTypes.DATE,
    valueType: filterBuilderValueTypes.DATE,
  },
  {
    name: 'seasonCount',
    label: () => translate('SeasonCount'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'issueProgress',
    label: () => translate('IssueProgress'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'path',
    label: () => translate('Path'),
    type: filterBuilderTypes.STRING,
  },
  {
    name: 'rootFolderPath',
    label: () => translate('RootFolderPath'),
    type: filterBuilderTypes.EXACT,
  },
  {
    name: 'sizeOnDisk',
    label: () => translate('SizeOnDisk'),
    type: filterBuilderTypes.NUMBER,
    valueType: filterBuilderValueTypes.BYTES,
  },
  {
    name: 'averageSizePerIssue',
    label: () => translate('AverageSizePerIssue'),
    type: filterBuilderTypes.NUMBER,
    valueType: filterBuilderValueTypes.BYTES,
  },
  {
    name: 'genres',
    label: () => translate('Genres'),
    type: filterBuilderTypes.ARRAY,
    optionsSelector: function (items: ReadonlyArray<Newspaper>) {
      const tagList = items.reduce<FilterBuilderTag<string, string>[]>(
        (acc, newspaper) => {
          newspaper.genres.forEach((genre) => {
            acc.push({
              id: genre,
              name: genre,
            });
          });

          return acc;
        },
        []
      );

      return tagList.sort(sortByProp('name'));
    },
  },
  {
    name: 'originalLanguage',
    label: () => translate('OriginalLanguage'),
    type: filterBuilderTypes.EXACT,
    optionsSelector: function (items: ReadonlyArray<Newspaper>) {
      const languageList = items.reduce<FilterBuilderTag<string, string>[]>(
        (acc, newspaper) => {
          if (newspaper.originalLanguage) {
            acc.push({
              id: newspaper.originalLanguage.name,
              name: newspaper.originalLanguage.name,
            });
          }

          return acc;
        },
        []
      );

      return languageList.sort(sortByProp('name'));
    },
  },
  {
    name: 'releaseGroups',
    label: () => translate('ReleaseGroups'),
    type: filterBuilderTypes.ARRAY,
  },
  {
    name: 'releaseTypes',
    label: () => translate('ReleaseTypes'),
    type: filterBuilderTypes.ARRAY,
    valueType: filterBuilderValueTypes.RELEASE_TYPES,
  },
  {
    name: 'issueFileQualities',
    label: () => translate('IssueFileQualities'),
    type: filterBuilderTypes.ARRAY,
    valueType: filterBuilderValueTypes.QUALITY,
  },
  {
    name: 'ratings',
    label: () => translate('Rating'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'ratingVotes',
    label: () => translate('RatingVotes'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'certification',
    label: () => translate('Certification'),
    type: filterBuilderTypes.EXACT,
  },
  {
    name: 'tags',
    label: () => translate('Tags'),
    type: filterBuilderTypes.ARRAY,
    valueType: filterBuilderValueTypes.TAG,
  },
  {
    name: 'useSceneNumbering',
    label: () => translate('SceneNumbering'),
    type: filterBuilderTypes.EXACT,
  },
  {
    name: 'hasMissingSeason',
    label: () => translate('HasMissingSeason'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.BOOL,
  },
  {
    name: 'seasonsMonitoredStatus',
    label: () => translate('SeasonsMonitoredStatus'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.MONITORED_STATUS,
  },
  {
    name: 'issuesMonitoredStatus',
    label: () => translate('IssuesMonitoredStatus'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.MONITORED_STATUS,
  },
  {
    name: 'year',
    label: () => translate('Year'),
    type: filterBuilderTypes.NUMBER,
  },
];

const DEFAULT_SERIES: Newspaper[] = [];

const useNewspaper = () => {
  const { data, ...result } = useApiQuery<Newspaper[]>({
    path: '/newspaper',
    queryOptions: {
      staleTime: 5 * 60 * 1000,
      gcTime: Infinity,
    },
  });

  const newspaperMap = useMemo(() => {
    if (!data) {
      return new Map<number, Newspaper>();
    }

    return new Map<number, Newspaper>(data.map((newspaper) => [newspaper.id, newspaper]));
  }, [data]);

  return {
    ...result,
    data: data ?? DEFAULT_SERIES,
    newspaperMap,
  };
};

export default useNewspaper;

export const useNewspaperIndex = () => {
  const { selectedFilterKey, sortKey, sortDirection } = useNewspaperOptions();
  const { data: newspaperData = [], ...queryResult } = useNewspaper();
  const customFilters = useCustomFiltersList('newspaper');

  const data = useMemo(() => {
    return clientSideFilterAndSort<
      Newspaper,
      typeof FILTER_PREDICATES,
      typeof SORT_PREDICATES
    >(newspaperData, {
      selectedFilterKey,
      filters: FILTERS,
      filterPredicates: FILTER_PREDICATES,
      customFilters,
      sortKey: sortKey as keyof Newspaper,
      sortDirection,
      secondarySortKey: 'sortTitle',
      secondarySortDirection: 'ascending',
      sortPredicates: SORT_PREDICATES,
    });
  }, [customFilters, newspaperData, selectedFilterKey, sortKey, sortDirection]);

  return {
    ...queryResult,
    data: data.data,
    totalItems: data.totalItems,
  };
};

export const useHasNewspaper = () => {
  const { data: newspaperData = [] } = useNewspaper();

  return useMemo(() => {
    return newspaperData.length > 0;
  }, [newspaperData]);
};

export const useSingleNewspaper = (newspaperId?: number) => {
  const { newspaperMap } = useNewspaper();

  return useMemo(() => {
    if (!newspaperId) {
      return undefined;
    }

    return newspaperMap.get(newspaperId);
  }, [newspaperMap, newspaperId]);
};

export const useMultipleNewspaper = (newspaperIds: number[]) => {
  const { newspaperMap } = useNewspaper();

  return useMemo(() => {
    if (newspaperIds.length === 0) {
      return DEFAULT_SERIES;
    }

    return newspaperIds.reduce((acc: Newspaper[], newspaperId) => {
      const newspaper = newspaperMap.get(newspaperId);

      if (newspaper) {
        acc.push(newspaper);
      }

      return acc;
    }, []);
  }, [newspaperMap, newspaperIds]);
};

interface SaveNewspaperPayload extends Partial<Newspaper> {
  id: number;
}

interface SaveNewspaperRequest extends Omit<SaveNewspaperPayload, 'seasons'> {
  seasons?: Omit<Season, 'statistics'>[];
}

interface DeleteNewspaperPayload {
  deleteFiles?: boolean;
  addImportListExclusion?: boolean;
}

interface ToggleNewspaperMonitoredPayload {
  monitored: boolean;
}

interface ToggleSeasonMonitoredPayload {
  seasonNumber: number;
  monitored: boolean;
}

interface UpdateNewspaperMonitorPayload {
  newspaper: {
    id: number;
    monitored?: boolean;
    seasons?: {
      seasonNumber: number;
      monitored: boolean;
    }[];
  }[];
  monitoringOptions?: {
    monitor: string;
  };
}

interface BulkDeleteNewspaperPayload {
  newspaperIds: number[];
  deleteFiles?: boolean;
  addImportListExclusion?: boolean;
}

interface SaveNewspaperEditorPayload {
  newspaperIds: number[];
  monitored?: boolean;
  qualityProfileId?: number;
  newspaperType?: string;
  seasonFolder?: boolean;
  rootFolderPath?: string;
  tags?: number[];
  applyTags?: string;
}

export const useSaveNewspaper = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    Newspaper,
    SaveNewspaperRequest,
    { data: SaveNewspaperRequest; moveFiles: boolean }
  >({
    path: '/newspaper',
    method: 'PUT',
    getRequest: ({ data, moveFiles }) => ({
      body: data,
      queryParams: { moveFiles },
    }),
    mutationOptions: {
      onSuccess: (updatedNewspaper) => {
        queryClient.setQueryData<Newspaper[]>(['/newspaper'], (oldNewspaper) => {
          if (!oldNewspaper) {
            return oldNewspaper;
          }

          return oldNewspaper.map((newspaper) => {
            if (newspaper.id === updatedNewspaper.id) {
              return {
                ...newspaper,
                ...updatedNewspaper,
              };
            }

            return newspaper;
          });
        });
      },
    },
  });

  const saveNewspaper = useCallback(
    (
      {
        alternateTitles,
        images,
        seasons,
        seasonTypes,
        statistics,
        translations,
        ...payload
      }: SaveNewspaperPayload,
      moveFiles = false
    ) => {
      mutate({
        data: {
          ...payload,
          seasons: seasons?.map(({ statistics, ...season }) => season),
        },
        moveFiles,
      });
    },
    [mutate]
  );

  return {
    saveNewspaper,
    isSaving: isPending,
    saveError: error,
  };
};

export const useDeleteNewspaper = (
  newspaperId: number,
  options: DeleteNewspaperPayload
) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<unknown, void>({
    path: `/newspaper/${newspaperId}`,
    queryParams: {
      ...options,
    },
    method: 'DELETE',
    mutationOptions: {
      onSuccess: () => {
        queryClient.setQueryData<Newspaper[]>(['/newspaper'], (oldNewspaper) => {
          if (!oldNewspaper) {
            return oldNewspaper;
          }

          return oldNewspaper.filter((newspaper) => newspaper.id !== newspaperId);
        });
      },
    },
  });

  return {
    deleteNewspaper: mutate,
    isDeleting: isPending,
    deleteError: error,
  };
};

export const useToggleNewspaperMonitored = (newspaperId: number) => {
  const queryClient = useQueryClient();
  const newspaper = useSingleNewspaper(newspaperId);

  const { mutate, isPending, error } = useApiMutation<
    Newspaper,
    ToggleNewspaperMonitoredPayload
  >({
    path: '/newspaper',
    method: 'PUT',
    mutationOptions: {
      onSuccess: (updatedNewspaper) => {
        queryClient.setQueryData<Newspaper[]>(['/newspaper'], (oldNewspaper) => {
          if (!oldNewspaper) {
            return oldNewspaper;
          }

          return oldNewspaper.map((newspaper) =>
            newspaper.id === updatedNewspaper.id ? updatedNewspaper : newspaper
          );
        });
      },
    },
  });
  const toggleNewspaperMonitored = useCallback(
    (payload: ToggleNewspaperMonitoredPayload) => {
      return mutate({ ...newspaper, ...payload });
    },
    [newspaper, mutate]
  );

  return {
    toggleNewspaperMonitored,
    isTogglingNewspaperMonitored: isPending,
    toggleNewspaperMonitoredError: error,
  };
};

export const useToggleSeasonMonitored = (newspaperId: number) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    Newspaper,
    ToggleSeasonMonitoredPayload
  >({
    path: `/newspaper/${newspaperId}/season`,
    method: 'PUT',
    mutationOptions: {
      onSuccess: (updatedNewspaper) => {
        queryClient.setQueryData<Newspaper[]>(['/newspaper'], (oldNewspaper) => {
          if (!oldNewspaper) {
            return oldNewspaper;
          }

          return oldNewspaper.map((newspaper) => {
            if (newspaper.id === updatedNewspaper.id) {
              return {
                ...newspaper,
                seasons: newspaper.seasons.map((season) => {
                  const updatedSeason = updatedNewspaper.seasons.find(
                    (s) => s.seasonNumber === season.seasonNumber
                  );

                  if (updatedSeason) {
                    return {
                      ...season,
                      ...updatedSeason,
                    };
                  }

                  return season;
                }),
              };
            }

            return newspaper;
          });
        });
      },
    },
  });

  return {
    toggleSeasonMonitored: mutate,
    isTogglingSeasonMonitored: isPending,
    toggleSeasonMonitoredError: error,
  };
};

export const useUpdateNewspaperMonitor = (
  shouldFetchIssuesAfterUpdate = false
) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    void,
    UpdateNewspaperMonitorPayload
  >({
    path: '/seasonPass',
    method: 'POST',
    mutationOptions: {
      onSuccess: (_, variables) => {
        if (shouldFetchIssuesAfterUpdate) {
          variables.newspaper.forEach((s) => {
            queryClient.invalidateQueries({
              queryKey: ['/issue', { newspaperId: s.id }],
            });
          });
        }

        queryClient.setQueryData<Newspaper[]>(['/newspaper'], (oldNewspaper) => {
          if (!oldNewspaper) {
            return oldNewspaper;
          }

          const updatedNewspaperById = new Map(
            variables.newspaper.map((s) => [s.id, s])
          );

          return oldNewspaper.map((newspaper) => {
            const updatedNewspaper = updatedNewspaperById.get(newspaper.id);

            if (!updatedNewspaper) {
              return newspaper;
            }

            return {
              ...newspaper,
              monitored: updatedNewspaper.monitored ?? newspaper.monitored,
              seasons: newspaper.seasons.map((season) => {
                const updatedSeason = updatedNewspaper.seasons?.find(
                  (s) => s.seasonNumber === season.seasonNumber
                );

                if (updatedSeason) {
                  return {
                    ...season,
                    monitored: updatedSeason.monitored,
                  };
                }

                return season;
              }),
            };
          });
        });
      },
    },
  });

  return {
    updateNewspaperMonitor: mutate,
    isUpdatingNewspaperMonitor: isPending,
    updateNewspaperMonitorError: error,
  };
};

export const useSaveNewspaperEditor = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    Newspaper[],
    SaveNewspaperEditorPayload
  >({
    path: '/newspaper/editor',
    method: 'PUT',
    mutationOptions: {
      onSuccess: (updatedNewspaper) => {
        queryClient.setQueryData<Newspaper[]>(['/newspaper'], (oldNewspaper) => {
          if (!oldNewspaper) {
            return oldNewspaper;
          }

          const updatedNewspaperById = new Map(
            updatedNewspaper.map((updated) => [updated.id, updated])
          );

          return oldNewspaper.map((newspaper) => {
            const updatedNewspaperData = updatedNewspaperById.get(newspaper.id);

            if (updatedNewspaperData) {
              const {
                alternateTitles,
                images,
                rootFolderPath,
                statistics,
                ...propsToUpdate
              } = updatedNewspaperData;

              return { ...newspaper, ...propsToUpdate };
            }

            return newspaper;
          });
        });
      },
    },
  });

  return {
    saveNewspaperEditor: mutate,
    isSavingNewspaperEditor: isPending,
    saveNewspaperEditorError: error,
  };
};

export const useBulkDeleteNewspaper = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    void,
    BulkDeleteNewspaperPayload
  >({
    path: '/newspaper/editor',
    method: 'DELETE',
    mutationOptions: {
      onSuccess: (_, variables) => {
        const newspaperIds = new Set(variables.newspaperIds);

        queryClient.setQueryData<Newspaper[]>(['/newspaper'], (oldNewspaper) => {
          if (!oldNewspaper) {
            return oldNewspaper;
          }

          return oldNewspaper.filter((newspaper) => !newspaperIds.has(newspaper.id));
        });
      },
    },
  });

  return {
    bulkDeleteNewspaper: mutate,
    isBulkDeleting: isPending,
    bulkDeleteError: error,
  };
};
