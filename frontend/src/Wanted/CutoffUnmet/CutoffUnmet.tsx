import React, {
  PropsWithChildren,
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react';
import QueueDetailsProvider from 'Activity/Queue/Details/QueueDetailsProvider';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import Alert from 'Components/Alert';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import FilterMenu from 'Components/Menu/FilterMenu';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageHeading from 'Components/Page/PageHeading';
import PageMessage from 'Components/Page/PageMessage';
import { OverflowDivider } from 'Components/Page/Toolbar/Overflow';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import PageToolbarSeparator from 'Components/Page/Toolbar/PageToolbarSeparator';
import PageToolbarSpacer from 'Components/Page/Toolbar/PageToolbarSpacer';
import ToolbarItem from 'Components/Page/Toolbar/ToolbarItem';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import TableOptionsModal from 'Components/Table/TableOptions/TableOptionsModal';
import TablePager from 'Components/Table/TablePager';
import Issue from 'Issue/Issue';
import { useToggleIssuesMonitored } from 'Issue/useIssue';
import IssueFileProvider from 'IssueFile/IssueFileProvider';
import { Filter } from 'Filters/Filter';
import { useCustomFiltersList } from 'Filters/useCustomFilters';
import { align, icons, kinds } from 'Helpers/Props';
import { SortDirection } from 'Helpers/Props/sortDirections';
import { CheckInputChanged } from 'typings/inputs';
import { TableOptionsChangePayload } from 'typings/Table';
import getFilterValue from 'Utilities/Filter/getFilterValue';
import selectUniqueIds from 'Utilities/Object/selectUniqueIds';
import {
  registerPagePopulator,
  unregisterPagePopulator,
} from 'Utilities/pagePopulator';
import translate from 'Utilities/String/translate';
import toWantedSearchCommandBody from 'Wanted/toWantedSearchCommandBody';
import CutoffUnmetFilterModal from './CutoffUnmetFilterModal';
import {
  setCutoffUnmetOption,
  setCutoffUnmetOptions,
  setCutoffUnmetSort,
  useCutoffUnmetOptions,
} from './cutoffUnmetOptionsStore';
import CutoffUnmetRow from './CutoffUnmetRow';
import useCutoffUnmet, { FILTERS } from './useCutoffUnmet';

function getMonitoredValue(
  filters: Filter[],
  selectedFilterKey: string | number
): boolean {
  return !!getFilterValue(filters, selectedFilterKey, 'monitored', false);
}

function CutoffUnmetContent() {
  const executeCommand = useExecuteCommand();

  const {
    records,
    totalPages,
    totalRecords,
    error,
    isFetching,
    isLoading,
    page,
    goToPage,
    refetch,
    filters: activeFilters,
  } = useCutoffUnmet();

  const customFilters = useCustomFiltersList('wanted.cutoffUnmet');

  const { columns, pageSize, sortKey, sortDirection, selectedFilterKey } =
    useCutoffUnmetOptions();

  const isSearchingForAllIssues = useCommandExecuting(
    CommandNames.CutoffUnmetIssueSearch
  );
  const isSearchingForSelectedIssues = useCommandExecuting(
    CommandNames.IssueSearch
  );

  const {
    allSelected,
    allUnselected,
    anySelected,
    getSelectedIds,
    selectAll,
    unselectAll,
  } = useSelect<Issue>();

  const [isConfirmSearchAllModalOpen, setIsConfirmSearchAllModalOpen] =
    useState(false);

  const { toggleIssuesMonitored, isToggling } = useToggleIssuesMonitored([
    '/wanted/cutoff',
  ]);

  const isShowingMonitored = getMonitoredValue(FILTERS, selectedFilterKey);
  const isSearchingForIssues =
    isSearchingForAllIssues || isSearchingForSelectedIssues;

  const issueIds = useMemo(() => {
    return selectUniqueIds<Issue, number>(records, 'id');
  }, [records]);

  const issueFileIds = useMemo(() => {
    return selectUniqueIds<Issue, number>(records, 'issueFileId');
  }, [records]);

  const handleSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        selectAll();
      } else {
        unselectAll();
      }
    },
    [selectAll, unselectAll]
  );

  const handleSearchSelectedPress = useCallback(() => {
    executeCommand(
      {
        name: CommandNames.IssueSearch,
        issueIds: getSelectedIds(),
      },
      () => {
        refetch();
      }
    );
  }, [getSelectedIds, executeCommand, refetch]);

  const handleSearchAllPress = useCallback(() => {
    setIsConfirmSearchAllModalOpen(true);
  }, []);

  const handleConfirmSearchAllCutoffUnmetModalClose = useCallback(() => {
    setIsConfirmSearchAllModalOpen(false);
  }, []);

  const handleSearchAllCutoffUnmetConfirmed = useCallback(() => {
    executeCommand(
      toWantedSearchCommandBody(
        CommandNames.CutoffUnmetIssueSearch,
        activeFilters
      ),
      () => {
        refetch();
      }
    );

    setIsConfirmSearchAllModalOpen(false);
  }, [activeFilters, executeCommand, refetch]);

  const handleToggleSelectedPress = useCallback(() => {
    toggleIssuesMonitored({
      issueIds: getSelectedIds(),
      monitored: !isShowingMonitored,
    });
  }, [isShowingMonitored, getSelectedIds, toggleIssuesMonitored]);

  const handleFilterSelect = useCallback((filterKey: number | string) => {
    setCutoffUnmetOption('selectedFilterKey', filterKey);
  }, []);

  const handleSortPress = useCallback(
    (sortKey: string, sortDirection?: SortDirection) => {
      setCutoffUnmetSort({
        sortKey,
        sortDirection,
      });
    },
    []
  );

  const handleTableOptionChange = useCallback(
    (payload: TableOptionsChangePayload) => {
      setCutoffUnmetOptions(payload);

      if (payload.pageSize) {
        goToPage(1);
      }
    },
    [goToPage]
  );

  const [isTableOptionsModalOpen, setIsTableOptionsModalOpen] = useState(false);

  const handleTableOptionsPress = useCallback(() => {
    setIsTableOptionsModalOpen(true);
  }, []);

  const handleTableOptionsModalClose = useCallback(() => {
    setIsTableOptionsModalOpen(false);
  }, []);

  useEffect(() => {
    const repopulate = () => {
      refetch();
    };

    registerPagePopulator(repopulate, [
      'newspaperUpdated',
      'issueFileUpdated',
      'issueFileDeleted',
    ]);

    return () => {
      unregisterPagePopulator(repopulate);
    };
  }, [refetch]);

  return (
    <CutoffUnmetProvider
      issueIds={issueIds}
      issueFileIds={issueFileIds}
    >
      <PageContent title={translate('CutoffUnmet')}>
        <PageToolbar>
          <ToolbarItem
            id="search"
            priority={1}
            groupId="left-a"
            label={
              anySelected ? translate('SearchSelected') : translate('SearchAll')
            }
            iconName={icons.SEARCH}
            isDisabled={isSearchingForIssues}
            isSpinning={isSearchingForIssues}
            onPress={
              anySelected ? handleSearchSelectedPress : handleSearchAllPress
            }
          />

          <OverflowDivider groupId="left-a">
            <PageToolbarSeparator />
          </OverflowDivider>

          <ToolbarItem
            id="toggle-monitored"
            priority={1}
            groupId="left-b"
            label={
              isShowingMonitored
                ? translate('UnmonitorSelected')
                : translate('MonitorSelected')
            }
            iconName={icons.MONITORED}
            isDisabled={!anySelected}
            isSpinning={isToggling}
            onPress={handleToggleSelectedPress}
          />

          <PageToolbarSpacer />

          <ToolbarItem
            id="options"
            priority={2}
            groupId="right"
            label={translate('Options')}
            iconName={icons.TABLE}
            onPress={handleTableOptionsPress}
          />

          <ToolbarItem id="filter" pinned={true}>
            <FilterMenu
              alignMenu={align.RIGHT}
              selectedFilterKey={selectedFilterKey}
              filters={FILTERS}
              customFilters={customFilters}
              filterModalConnectorComponent={CutoffUnmetFilterModal}
              onFilterSelect={handleFilterSelect}
            />
          </ToolbarItem>
        </PageToolbar>

        <PageContentBody>
          <PageHeading
            scope={translate('Wanted')}
            title={translate('CutoffUnmet')}
          />

          {isFetching && isLoading ? <LoadingIndicator /> : null}

          {!isFetching && error ? (
            <Alert kind={kinds.DANGER}>
              {translate('CutoffUnmetLoadError')}
            </Alert>
          ) : null}

          {!isLoading && !error && !records.length ? (
            <PageMessage>{translate('CutoffUnmetNoItems')}</PageMessage>
          ) : null}

          {!isLoading && !error && !!records.length ? (
            <div>
              <Table
                selectAll={true}
                allSelected={allSelected}
                allUnselected={allUnselected}
                columns={columns}
                pageSize={pageSize}
                sortKey={sortKey}
                sortDirection={sortDirection}
                onTableOptionChange={handleTableOptionChange}
                onSelectAllChange={handleSelectAllChange}
                onSortPress={handleSortPress}
              >
                <TableBody>
                  {records.map((item) => {
                    return (
                      <CutoffUnmetRow
                        key={item.id}
                        columns={columns}
                        {...item}
                      />
                    );
                  })}
                </TableBody>
              </Table>

              <TablePager
                page={page}
                totalPages={totalPages}
                totalRecords={totalRecords}
                isFetching={isFetching}
                onPageSelect={goToPage}
              />

              <ConfirmModal
                isOpen={isConfirmSearchAllModalOpen}
                kind={kinds.DANGER}
                title={translate('SearchForCutoffUnmetIssues')}
                message={
                  <div>
                    <div>
                      {translate(
                        'SearchForCutoffUnmetIssuesConfirmationCount',
                        { totalRecords }
                      )}
                    </div>
                    <div>{translate('MassSearchCancelWarning')}</div>
                  </div>
                }
                confirmLabel={translate('Search')}
                onConfirm={handleSearchAllCutoffUnmetConfirmed}
                onCancel={handleConfirmSearchAllCutoffUnmetModalClose}
              />
            </div>
          ) : null}
        </PageContentBody>

        <TableOptionsModal
          isOpen={isTableOptionsModalOpen}
          columns={columns}
          pageSize={pageSize}
          onTableOptionChange={handleTableOptionChange}
          onModalClose={handleTableOptionsModalClose}
        />
      </PageContent>
    </CutoffUnmetProvider>
  );
}

export default function CutoffUnmet() {
  const { records } = useCutoffUnmet();

  return (
    <SelectProvider<Issue> items={records}>
      <CutoffUnmetContent />
    </SelectProvider>
  );
}

function CutoffUnmetProvider({
  issueIds,
  issueFileIds,
  children,
}: PropsWithChildren<{ issueIds: number[]; issueFileIds: number[] }>) {
  return (
    <QueueDetailsProvider issueIds={issueIds}>
      <IssueFileProvider issueFileIds={issueFileIds}>
        {children}
      </IssueFileProvider>
    </QueueDetailsProvider>
  );
}
