import classNames from 'classnames';
import React, { useCallback, useMemo, useRef, useState } from 'react';
import QueueDetailsProvider from 'Activity/Queue/Details/QueueDetailsProvider';
import { useAppDimension } from 'App/appStore';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import Alert from 'Components/Alert';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageJumpBar, { PageJumpBarItems } from 'Components/Page/PageJumpBar';
import { OverflowDivider } from 'Components/Page/Toolbar/Overflow';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import { PageToolbarButtonProps } from 'Components/Page/Toolbar/PageToolbarButton';
import PageToolbarSeparator from 'Components/Page/Toolbar/PageToolbarSeparator';
import PageToolbarSpacer from 'Components/Page/Toolbar/PageToolbarSpacer';
import ToolbarItem from 'Components/Page/Toolbar/ToolbarItem';
import TableOptionsModal from 'Components/Table/TableOptions/TableOptionsModal';
import { useCustomFiltersList } from 'Filters/useCustomFilters';
import { icons, kinds } from 'Helpers/Props';
import { DESCENDING } from 'Helpers/Props/sortDirections';
import NoNewspaper from 'Newspaper/NoNewspaper';
import Newspaper from 'Newspaper/Newspaper';
import {
  setNewspaperOption,
  setNewspaperSort,
  setNewspaperTableOptions,
  useNewspaperOptions,
} from 'Newspaper/newspaperOptionsStore';
import { FILTERS, useNewspaperIndex } from 'Newspaper/useNewspaper';
import { TableOptionsChangePayload } from 'typings/Table';
import translate from 'Utilities/String/translate';
import NewspaperIndexFilterMenu from './Menus/NewspaperIndexFilterMenu';
import NewspaperIndexSortMenu from './Menus/NewspaperIndexSortMenu';
import NewspaperIndexViewMenu from './Menus/NewspaperIndexViewMenu';
import NewspaperIndexOverviewOptionsModal from './Overview/Options/NewspaperIndexOverviewOptionsModal';
import NewspaperIndexOverviews from './Overview/NewspaperIndexOverviews';
import NewspaperIndexPosterOptionsModal from './Posters/Options/NewspaperIndexPosterOptionsModal';
import NewspaperIndexPosters from './Posters/NewspaperIndexPosters';
import NewspaperIndexSelectAllButton from './Select/NewspaperIndexSelectAllButton';
import NewspaperIndexSelectAllMenuItem from './Select/NewspaperIndexSelectAllMenuItem';
import NewspaperIndexSelectFooter from './Select/NewspaperIndexSelectFooter';
import NewspaperIndexSelectModeButton from './Select/NewspaperIndexSelectModeButton';
import NewspaperIndexSelectModeMenuItem from './Select/NewspaperIndexSelectModeMenuItem';
import NewspaperIndexFooter from './NewspaperIndexFooter';
import NewspaperIndexTable from './Table/NewspaperIndexTable';
import NewspaperIndexTableOptions from './Table/NewspaperIndexTableOptions';
import styles from './NewspaperIndex.module.css';

function getViewComponent(view: string) {
  if (view === 'posters') return NewspaperIndexPosters;
  if (view === 'overview') return NewspaperIndexOverviews;

  return NewspaperIndexTable;
}

function getOptionsIcon(view: string) {
  if (view === 'posters') return icons.POSTER;
  if (view === 'overview') return icons.OVERVIEW;

  return icons.TABLE;
}

function NewspaperIndex() {
  const newspaperIndex = useNewspaperIndex();

  return (
    <QueueDetailsProvider all={true}>
      <SelectProvider items={newspaperIndex.data}>
        <NewspaperIndexBody newspaperIndex={newspaperIndex} />
      </SelectProvider>
    </QueueDetailsProvider>
  );
}

interface NewspaperIndexBodyProps {
  newspaperIndex: ReturnType<typeof useNewspaperIndex>;
}

function NewspaperIndexBody({ newspaperIndex }: NewspaperIndexBodyProps) {
  const {
    isLoading: isFetching,
    isFetched,
    isError: error,
    data,
    totalItems,
  } = newspaperIndex;

  const { selectedFilterKey, sortKey, sortDirection, view, columns } =
    useNewspaperOptions();
  const filters = FILTERS;

  const customFilters = useCustomFiltersList('newspaper');

  const executeCommand = useExecuteCommand();
  const isRssSyncExecuting = useCommandExecuting(CommandNames.RssSync);
  const isRefreshingNewspaper = useCommandExecuting(CommandNames.RefreshNewspaper);
  const isSmallScreen = useAppDimension('isSmallScreen');
  const scrollerRef = useRef<HTMLDivElement>(null);
  const [isOptionsModalOpen, setIsOptionsModalOpen] = useState(false);
  const [jumpToCharacter, setJumpToCharacter] = useState<string | undefined>(
    undefined
  );
  const [isSelectMode, setIsSelectMode] = useState(false);
  const { anySelected, getSelectedIds } = useSelect<Newspaper>();

  let refreshLabel = translate('UpdateAll');

  if (anySelected) {
    refreshLabel = translate('UpdateSelected');
  } else if (selectedFilterKey !== 'all') {
    refreshLabel = translate('UpdateFiltered');
  }

  const handleRefreshNewspaperPress = useCallback(() => {
    const newspaperToRefresh =
      isSelectMode && anySelected ? getSelectedIds() : data.map((m) => m.id);

    executeCommand({
      name: CommandNames.RefreshNewspaper,
      newspaperIds: newspaperToRefresh,
    });
  }, [executeCommand, anySelected, isSelectMode, data, getSelectedIds]);

  const onRssSyncPress = useCallback(() => {
    executeCommand({
      name: CommandNames.RssSync,
    });
  }, [executeCommand]);

  const onSelectModePress = useCallback(() => {
    setIsSelectMode((val) => !val);
  }, []);

  const onTableOptionChange = useCallback(
    (
      payload: TableOptionsChangePayload & {
        tableOptions?: { showBanners?: boolean; showSearchAction?: boolean };
      }
    ) => {
      if (payload.tableOptions) {
        setNewspaperTableOptions(payload.tableOptions);
      } else if (payload.columns) {
        setNewspaperOption('columns', payload.columns);
      }
    },
    []
  );

  const onViewSelect = useCallback(
    (value: string) => {
      setNewspaperOption('view', value);

      if (scrollerRef.current) {
        scrollerRef.current.scrollTo(0, 0);
      }
    },
    [scrollerRef]
  );

  const onSortSelect = useCallback((value: string) => {
    setNewspaperSort({ sortKey: value });
  }, []);

  const onFilterSelect = useCallback((value: string | number) => {
    setNewspaperOption('selectedFilterKey', value);
  }, []);

  const onOptionsPress = useCallback(
    () => setIsOptionsModalOpen(true),
    [setIsOptionsModalOpen]
  );

  const onOptionsModalClose = useCallback(
    () => setIsOptionsModalOpen(false),
    [setIsOptionsModalOpen]
  );

  const onJumpBarItemPress = useCallback(
    (character: string) => {
      setJumpToCharacter(character);
    },
    [setJumpToCharacter]
  );

  const onScroll = useCallback(() => {
    setJumpToCharacter(undefined);
  }, [setJumpToCharacter]);

  const [tableOptionsModalOpen, setTableOptionsModalOpen] = useState(false);

  const handleTableOptionsPress = useCallback(
    () => setTableOptionsModalOpen(true),
    []
  );

  const handleTableOptionsModalClose = useCallback(
    () => setTableOptionsModalOpen(false),
    []
  );

  const handleOptionsTrigger = useCallback(() => {
    if (view === 'table') {
      handleTableOptionsPress();
    } else {
      onOptionsPress();
    }
  }, [view, handleTableOptionsPress, onOptionsPress]);

  const isLoaded = !!(!error && isFetched && data.length);
  const hasNoNewspaper = !totalItems;

  const renderSelectButton = useCallback(
    ({ label, iconName }: PageToolbarButtonProps) => (
      <NewspaperIndexSelectModeButton
        label={label}
        iconName={iconName}
        isSelectMode={isSelectMode}
        onPress={onSelectModePress}
      />
    ),
    [isSelectMode, onSelectModePress]
  );

  const renderSelectOverflow = useCallback(
    ({ label, iconName }: PageToolbarButtonProps) => (
      <NewspaperIndexSelectModeMenuItem
        label={label}
        iconName={iconName}
        isSelectMode={isSelectMode}
        onPress={onSelectModePress}
      />
    ),
    [isSelectMode, onSelectModePress]
  );

  const renderSelectAllButton = useCallback(
    () => <NewspaperIndexSelectAllButton />,
    []
  );

  const renderSelectAllOverflow = useCallback(
    ({ label }: PageToolbarButtonProps) => (
      <NewspaperIndexSelectAllMenuItem label={label} isSelectMode={isSelectMode} />
    ),
    [isSelectMode]
  );

  const jumpBarItems: PageJumpBarItems = useMemo(() => {
    // Reset if not sorting by sortTitle
    if (sortKey !== 'sortTitle') {
      return {
        characters: {},
        order: [],
      };
    }

    const characters = data.reduce((acc: Record<string, number>, item) => {
      let char = item.sortTitle.charAt(0);

      if (!isNaN(Number(char))) {
        char = '#';
      }

      if (char in acc) {
        acc[char] = acc[char] + 1;
      } else {
        acc[char] = 1;
      }

      return acc;
    }, {});

    const order = Object.keys(characters).sort();

    // Reverse if sorting descending
    if (sortDirection === DESCENDING) {
      order.reverse();
    }

    return {
      characters,
      order,
    };
  }, [data, sortKey, sortDirection]);
  const showJumpBar = isLoaded && !!jumpBarItems.order.length;

  const ViewComponent = useMemo(() => getViewComponent(view), [view]);

  return (
    <PageContent title={translate('Newspaper')}>
      <PageToolbar>
        <ToolbarItem
          id="refresh"
          priority={1}
          groupId="left-a"
          label={refreshLabel}
          iconName={icons.REFRESH}
          isSpinning={isRefreshingNewspaper}
          isDisabled={hasNoNewspaper}
          onPress={handleRefreshNewspaperPress}
        />

        <ToolbarItem
          id="rss"
          priority={1}
          groupId="left-a"
          label={translate('RssSync')}
          iconName={icons.RSS}
          isSpinning={isRssSyncExecuting}
          isDisabled={hasNoNewspaper}
          onPress={onRssSyncPress}
        />

        <OverflowDivider groupId="left-a">
          <PageToolbarSeparator />
        </OverflowDivider>

        <ToolbarItem
          id="select"
          priority={1}
          groupId="left-b"
          label={
            isSelectMode
              ? translate('StopSelecting')
              : translate('SelectMultipleNewspaper')
          }
          iconName={isSelectMode ? icons.SERIES_ENDED : icons.CHECK}
          renderButton={renderSelectButton}
          renderOverflow={renderSelectOverflow}
          onPress={onSelectModePress}
        />

        {isSelectMode ? (
          <ToolbarItem
            id="selectall"
            priority={1}
            groupId="left-b"
            label={translate('SelectAll')}
            iconName={icons.CHECK_SQUARE}
            renderButton={renderSelectAllButton}
            renderOverflow={renderSelectAllOverflow}
          />
        ) : null}

        <OverflowDivider groupId="left-b">
          <PageToolbarSeparator />
        </OverflowDivider>

        <PageToolbarSpacer />

        <ToolbarItem
          id="options"
          priority={2}
          groupId="right"
          label={translate('Options')}
          iconName={getOptionsIcon(view)}
          isDisabled={hasNoNewspaper}
          onPress={handleOptionsTrigger}
        />

        <OverflowDivider groupId="right">
          <PageToolbarSeparator />
        </OverflowDivider>

        <ToolbarItem id="view" pinned={true}>
          <NewspaperIndexViewMenu
            view={view}
            isDisabled={hasNoNewspaper}
            onViewSelect={onViewSelect}
          />
        </ToolbarItem>

        <ToolbarItem id="sort" pinned={true}>
          <NewspaperIndexSortMenu
            sortKey={sortKey}
            sortDirection={sortDirection}
            isDisabled={hasNoNewspaper}
            onSortSelect={onSortSelect}
          />
        </ToolbarItem>

        <ToolbarItem id="filter" pinned={true}>
          <NewspaperIndexFilterMenu
            selectedFilterKey={selectedFilterKey}
            filters={filters}
            customFilters={customFilters}
            isDisabled={hasNoNewspaper}
            onFilterSelect={onFilterSelect}
          />
        </ToolbarItem>
      </PageToolbar>
      <div className={styles.pageContentBodyWrapper}>
        <PageContentBody
          ref={scrollerRef}
          className={styles.contentBody}
          innerClassName={classNames(
            (styles as unknown as Record<string, string>)[
              `${view}InnerContentBody`
            ],
            showJumpBar && styles.hasJumpBar
          )}
          scrollPositionKey="newspaperIndex"
          onScroll={onScroll}
        >
          {isFetching && !isFetched ? <LoadingIndicator /> : null}

          {!isFetching && !!error ? (
            <Alert kind={kinds.DANGER}>{translate('NewspaperLoadError')}</Alert>
          ) : null}

          {isLoaded ? (
            <div className={styles.contentBodyContainer}>
              <ViewComponent
                scrollerRef={scrollerRef}
                items={data}
                sortKey={sortKey}
                sortDirection={sortDirection}
                jumpToCharacter={jumpToCharacter}
                isSelectMode={isSelectMode}
                isSmallScreen={isSmallScreen}
              />

              <NewspaperIndexFooter />
            </div>
          ) : null}

          {!error && isFetched && !data.length ? (
            <NoNewspaper totalItems={totalItems} />
          ) : null}
        </PageContentBody>
        {showJumpBar ? (
          <PageJumpBar items={jumpBarItems} onItemPress={onJumpBarItemPress} />
        ) : null}
      </div>

      {isSelectMode ? <NewspaperIndexSelectFooter /> : null}

      {view === 'posters' ? (
        <NewspaperIndexPosterOptionsModal
          isOpen={isOptionsModalOpen}
          onModalClose={onOptionsModalClose}
        />
      ) : null}
      {view === 'overview' ? (
        <NewspaperIndexOverviewOptionsModal
          isOpen={isOptionsModalOpen}
          onModalClose={onOptionsModalClose}
        />
      ) : null}

      <TableOptionsModal
        isOpen={tableOptionsModalOpen}
        columns={columns}
        optionsComponent={NewspaperIndexTableOptions}
        onTableOptionChange={onTableOptionChange}
        onModalClose={handleTableOptionsModalClose}
      />
    </PageContent>
  );
}

export default NewspaperIndex;
