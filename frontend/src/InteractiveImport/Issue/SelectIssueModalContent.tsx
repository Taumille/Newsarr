import React, { useCallback, useMemo, useState } from 'react';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import TextInput from 'Components/Form/TextInput';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Scroller from 'Components/Scroller/Scroller';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import Issue from 'Issue/Issue';
import {
  setIssueSelectionSort,
  useIssueSelectionOptions,
} from 'Issue/issueSelectionOptionsStore';
import useIssues from 'Issue/useIssues';
import { kinds, scrollDirections } from 'Helpers/Props';
import { SortDirection } from 'Helpers/Props/sortDirections';
import { CheckInputChanged, InputChanged } from 'typings/inputs';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import SelectIssueRow from './SelectIssueRow';
import styles from './SelectIssueModalContent.module.css';

const columns = [
  {
    name: 'issueNumber',
    label: '#',
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'title',
    label: () => translate('Title'),
    isVisible: true,
  },
  {
    name: 'airDate',
    label: () => translate('AirDate'),
    isVisible: true,
  },
];

export interface SelectedIssue {
  id: number;
  issues: Issue[];
}

interface SelectIssueModalContentProps {
  selectedIds: number[] | string[];
  newspaperId?: number;
  seasonNumbers?: number[];
  selectedDetails?: string;
  isAnime: boolean;
  modalTitle: string;
  onIssuesSelect(selectedIssues: SelectedIssue[]): unknown;
  onModalClose(): unknown;
}

function useSelectableIssues(
  newspaperId: number | undefined,
  seasonNumbers: number[] = []
) {
  const isMultiSeason = seasonNumbers.length > 1;

  const result = useIssues({
    newspaperId,
    seasonNumber: isMultiSeason ? undefined : seasonNumbers[0],
    isSelection: true,
  });

  const data = useMemo(() => {
    return isMultiSeason
      ? result.data.filter((e) => seasonNumbers.includes(e.seasonNumber))
      : result.data;
  }, [result.data, isMultiSeason, seasonNumbers]);

  return { ...result, data };
}

function SelectIssueModalContentInner(props: SelectIssueModalContentProps) {
  const {
    selectedIds,
    newspaperId,
    seasonNumbers,
    selectedDetails,
    isAnime,
    modalTitle,
    onIssuesSelect,
    onModalClose,
  } = props;

  const [filter, setFilter] = useState('');

  const { isFetching, isFetched, data, error } = useSelectableIssues(
    newspaperId,
    seasonNumbers
  );
  const isMultiSeason = (seasonNumbers?.length ?? 0) > 1;

  const { sortKey, sortDirection } = useIssueSelectionOptions();

  const {
    allSelected,
    allUnselected,
    selectedCount: selectedIssuesCount,
    getSelectedIds,
    selectAll,
    unselectAll,
  } = useSelect<Issue>();

  const filterIssueNumber = parseInt(filter);
  const errorMessage = getErrorMessage(error, translate('IssuesLoadError'));
  const selectedCount = selectedIds.length;
  const selectionIsValid =
    selectedIssuesCount > 0 && selectedIssuesCount % selectedCount === 0;

  const onFilterChange = useCallback(
    ({ value }: InputChanged<string>) => {
      setFilter(value.toLowerCase());
    },
    [setFilter]
  );

  const onSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        selectAll();
      } else {
        unselectAll();
      }
    },
    [selectAll, unselectAll]
  );

  const onSortPress = useCallback(
    (newSortKey: string, newSortDirection?: SortDirection) => {
      setIssueSelectionSort({
        sortKey: newSortKey,
        sortDirection: newSortDirection,
      });
    },
    []
  );

  const onIssuesSelectWrapper = useCallback(() => {
    const issueIds: number[] = getSelectedIds();

    const selectedIssues = data.reduce((acc: Issue[], item) => {
      if (issueIds.indexOf(item.id) > -1) {
        acc.push(item);
      }

      return acc;
    }, []);

    const issuesPerFile = selectedIssues.length / selectedIds.length;
    const sortedIssues = selectedIssues.sort((a, b) => {
      return a.seasonNumber - b.seasonNumber;
    });

    const mappedIssues = selectedIds.map((id, index): SelectedIssue => {
      const startingIndex = index * issuesPerFile;
      const issues = sortedIssues.slice(
        startingIndex,
        startingIndex + issuesPerFile
      );

      return {
        id: id as number,
        issues,
      };
    });

    onIssuesSelect(mappedIssues);
  }, [selectedIds, data, getSelectedIds, onIssuesSelect]);

  let details = selectedDetails;

  if (!details) {
    details =
      selectedCount > 1
        ? translate('CountSelectedFiles', { selectedCount })
        : translate('CountSelectedFile', { selectedCount });
  }

  const items = useMemo(() => {
    const { data: sorted } = clientSideFilterAndSort<Issue>(data, {
      sortKey,
      sortDirection,
    });

    return isMultiSeason
      ? [...sorted].sort((a, b) => a.seasonNumber - b.seasonNumber)
      : sorted;
  }, [data, sortKey, sortDirection, isMultiSeason]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('SelectIssuesModalTitle', { modalTitle })}
      </ModalHeader>

      <ModalBody
        className={styles.modalBody}
        scrollDirection={scrollDirections.NONE}
      >
        <TextInput
          className={styles.filterInput}
          placeholder={translate('FilterIssuesPlaceholder')}
          name="filter"
          value={filter}
          autoFocus={true}
          onChange={onFilterChange}
        />

        <Scroller className={styles.scroller} autoFocus={false}>
          {isFetching ? <LoadingIndicator /> : null}

          {error ? <div>{errorMessage}</div> : null}

          {isFetched && !!items.length ? (
            <Table
              columns={columns}
              selectAll={true}
              allSelected={allSelected}
              allUnselected={allUnselected}
              sortKey={sortKey}
              sortDirection={sortDirection}
              onSortPress={onSortPress}
              onSelectAllChange={onSelectAllChange}
            >
              <TableBody>
                {items.map((item) => {
                  return item.title.toLowerCase().includes(filter) ||
                    item.issueNumber === filterIssueNumber ? (
                    <SelectIssueRow
                      key={item.id}
                      id={item.id}
                      seasonNumber={
                        isMultiSeason ? item.seasonNumber : undefined
                      }
                      issueNumber={item.issueNumber}
                      absoluteIssueNumber={item.absoluteIssueNumber}
                      title={item.title}
                      airDate={item.airDate}
                      isAnime={isAnime}
                      unverifiedSceneNumbering={item.unverifiedSceneNumbering}
                    />
                  ) : null;
                })}
              </TableBody>
            </Table>
          ) : null}

          {isFetched && !data.length
            ? translate('NoIssuesFoundForSelectedSeason')
            : null}
        </Scroller>
      </ModalBody>

      <ModalFooter className={styles.footer}>
        <div className={styles.details}>{details}</div>

        <div className={styles.buttons}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <Button
            kind={kinds.SUCCESS}
            isDisabled={!selectionIsValid}
            onPress={onIssuesSelectWrapper}
          >
            {translate('SelectIssues')}
          </Button>
        </div>
      </ModalFooter>
    </ModalContent>
  );
}

function SelectIssueModalContent(props: SelectIssueModalContentProps) {
  const { data } = useSelectableIssues(props.newspaperId, props.seasonNumbers);

  return (
    <SelectProvider items={data}>
      <SelectIssueModalContentInner {...props} />
    </SelectProvider>
  );
}

export default SelectIssueModalContent;
