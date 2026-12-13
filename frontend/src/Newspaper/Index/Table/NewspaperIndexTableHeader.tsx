import classNames from 'classnames';
import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import Column from 'Components/Table/Column';
import TableOptionsButton from 'Components/Table/TableOptions/TableOptionsButton';
import TableOptionsModalWrapper from 'Components/Table/TableOptions/TableOptionsModalWrapper';
import VirtualTableHeader from 'Components/Table/VirtualTableHeader';
import VirtualTableHeaderCell from 'Components/Table/VirtualTableHeaderCell';
import VirtualTableSelectAllHeaderCell from 'Components/Table/VirtualTableSelectAllHeaderCell';
import { SortDirection } from 'Helpers/Props/sortDirections';
import {
  setNewspaperOption,
  setNewspaperSort,
  setNewspaperTableOptions,
} from 'Newspaper/newspaperOptionsStore';
import { CheckInputChanged } from 'typings/inputs';
import { TableOptionsChangePayload } from 'typings/Table';
import hasGrowableColumns from './hasGrowableColumns';
import NewspaperIndexTableOptions from './NewspaperIndexTableOptions';
import styles from './NewspaperIndexTableHeader.module.css';

interface NewspaperIndexTableHeaderProps {
  showBanners: boolean;
  columns: Column[];
  sortKey?: string;
  sortDirection?: SortDirection;
  isSelectMode: boolean;
}

function NewspaperIndexTableHeader(props: NewspaperIndexTableHeaderProps) {
  const { showBanners, columns, sortKey, sortDirection, isSelectMode } = props;
  const { allSelected, allUnselected, selectAll, unselectAll } = useSelect();

  const onSortPress = useCallback(
    (sortKey: string, sortDirection?: SortDirection) => {
      setNewspaperSort({ sortKey, sortDirection });
    },
    []
  );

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

  return (
    <VirtualTableHeader>
      {isSelectMode ? (
        <VirtualTableSelectAllHeaderCell
          allSelected={allSelected}
          allUnselected={allUnselected}
          onSelectAllChange={onSelectAllChange}
        />
      ) : null}

      {columns.map((column) => {
        const { name, label, isSortable, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'actions') {
          return (
            <VirtualTableHeaderCell
              key={name}
              className={styles[name]}
              name={name}
              isSortable={false}
            >
              <TableOptionsModalWrapper
                columns={columns}
                optionsComponent={NewspaperIndexTableOptions}
                onTableOptionChange={onTableOptionChange}
              >
                <TableOptionsButton />
              </TableOptionsModalWrapper>
            </VirtualTableHeaderCell>
          );
        }

        return (
          <VirtualTableHeaderCell
            key={name}
            className={classNames(
              // eslint-disable-next-line @typescript-eslint/ban-ts-comment
              // @ts-ignore
              styles[name],
              name === 'sortTitle' && showBanners && styles.banner,
              name === 'sortTitle' &&
                showBanners &&
                !hasGrowableColumns(columns) &&
                styles.bannerGrow
            )}
            name={name}
            sortKey={sortKey}
            sortDirection={sortDirection}
            isSortable={isSortable}
            onSortPress={onSortPress}
          >
            {typeof label === 'function' ? label() : label}
          </VirtualTableHeaderCell>
        );
      })}
    </VirtualTableHeader>
  );
}

export default NewspaperIndexTableHeader;
