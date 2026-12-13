import Column from 'Components/Table/Column';
import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import translate from 'Utilities/String/translate';

export type ShowStatusMode = 'deleted' | 'continuing' | 'upcoming' | 'ended';

export interface NewspaperOptions {
  selectedFilterKey: string | number;
  sortKey: string;
  sortDirection: 'ascending' | 'descending';
  view: string;
  columns: Column[];
  posterOptions: {
    detailedProgressBar: boolean;
    size: 'small' | 'medium' | 'large';
    showTitle: boolean;
    showMonitored: boolean;
    showQualityProfile: boolean;
    showTags: boolean;
    showSearchAction: boolean;
    showStatuses: ShowStatusMode[];
  };
  overviewOptions: {
    detailedProgressBar: boolean;
    size: 'small' | 'medium' | 'large';
    showMonitored: boolean;
    showNetwork: boolean;
    showQualityProfile: boolean;
    showPreviousAiring: boolean;
    showAdded: boolean;
    showSeasonCount: boolean;
    showPath: boolean;
    showSizeOnDisk: boolean;
    showTags: boolean;
    showSearchAction: boolean;
  };
  tableOptions: {
    showBanners: boolean;
    showSearchAction: boolean;
  };
  deleteOptions: {
    addImportListExclusion: boolean;
  };
}

const { useOptions, useOption, setOptions, setOption, setSort, getOptions } =
  createOptionsStore<NewspaperOptions>('newspaper_options', () => {
    return {
      selectedFilterKey: 'all',
      sortKey: 'sortTitle',
      sortDirection: 'ascending',
      secondarySortKey: 'sortTitle',
      secondarySortDirection: 'ascending',
      view: 'posters',
      posterOptions: {
        detailedProgressBar: true,
        size: 'large',
        showTitle: false,
        showMonitored: true,
        showQualityProfile: true,
        showTags: false,
        showSearchAction: false,
        showStatuses: ['deleted'],
      },
      overviewOptions: {
        detailedProgressBar: true,
        size: 'medium',
        showMonitored: true,
        showNetwork: true,
        showQualityProfile: true,
        showPreviousAiring: false,
        showAdded: false,
        showSeasonCount: true,
        showPath: false,
        showSizeOnDisk: false,
        showTags: false,
        showSearchAction: false,
      },
      tableOptions: {
        showBanners: false,
        showSearchAction: false,
      },
      deleteOptions: {
        addImportListExclusion: false,
      },
      columns: [
        {
          name: 'status',
          label: '',
          columnLabel: () => translate('Status'),
          isSortable: true,
          isVisible: true,
          isModifiable: 'disabled',
        },
        {
          name: 'sortTitle',
          label: () => translate('NewspaperTitle'),
          isSortable: true,
          isVisible: true,
          isModifiable: 'disabled',
        },
        {
          name: 'newspaperType',
          label: () => translate('Type'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'network',
          label: () => translate('Network'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'qualityProfileId',
          label: () => translate('QualityProfile'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'nextAiring',
          label: () => translate('NextAiring'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'previousAiring',
          label: () => translate('PreviousAiring'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'originalCountry',
          label: () => translate('OriginalCountry'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'originalLanguage',
          label: () => translate('OriginalLanguage'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'added',
          label: () => translate('Added'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'seasonCount',
          label: () => translate('Seasons'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'seasonFolder',
          label: () => translate('SeasonFolder'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'issueProgress',
          label: () => translate('Issues'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'issueCount',
          label: () => translate('IssueCount'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'latestSeason',
          label: () => translate('LatestSeason'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'year',
          label: () => translate('Year'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'path',
          label: () => translate('Path'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'sizeOnDisk',
          label: () => translate('SizeOnDisk'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'averageSizePerIssue',
          label: () => translate('AverageSize'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'genres',
          label: () => translate('Genres'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'ratings',
          label: () => translate('Rating'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'certification',
          label: () => translate('Certification'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'releaseGroups',
          label: () => translate('ReleaseGroups'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'releaseTypes',
          label: () => translate('ReleaseTypes'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'issueFileQualities',
          label: () => translate('IssueFileQualities'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'tags',
          label: () => translate('Tags'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'useSceneNumbering',
          label: () => translate('SceneNumbering'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'monitorNewItems',
          label: () => translate('MonitorNewSeasons'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'language',
          label: () => translate('Language'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'seasonType',
          label: () => translate('SeasonType'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'actions',
          label: '',
          columnLabel: () => translate('Actions'),
          isVisible: true,
          isModifiable: 'disabled',
        },
      ],
    };
  });

export const useNewspaperOptions = useOptions;
export const setNewspaperOptions = setOptions;
export const useNewspaperOption = useOption;
export const setNewspaperOption = setOption;
export const setNewspaperSort = setSort;

export const useNewspaperPosterOptions = () => useOption('posterOptions');

export const setNewspaperPosterOptions = (
  options: Partial<NewspaperOptions['posterOptions']>
) => {
  const currentOptions = getOptions().posterOptions;
  setNewspaperOption('posterOptions', { ...currentOptions, ...options });
};

export const useNewspaperOverviewOptions = () => useOption('overviewOptions');

export const setNewspaperOverviewOptions = (
  options: Partial<NewspaperOptions['overviewOptions']>
) => {
  const currentOptions = getOptions().overviewOptions;
  setNewspaperOption('overviewOptions', { ...currentOptions, ...options });
};

export const useNewspaperTableOptions = () => useOption('tableOptions');

export const setNewspaperTableOptions = (
  options: Partial<NewspaperOptions['tableOptions']>
) => {
  const currentOptions = getOptions().tableOptions;
  setNewspaperOption('tableOptions', { ...currentOptions, ...options });
};

export const useNewspaperDeleteOptions = () => useOption('deleteOptions');

export const setNewspaperDeleteOptions = (
  options: Partial<NewspaperOptions['deleteOptions']>
) => {
  const currentOptions = getOptions().deleteOptions;
  setNewspaperOption('deleteOptions', { ...currentOptions, ...options });
};
