import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import Issue from 'Issue/Issue';
import IssueSearchCell from 'Issue/IssueSearchCell';
import IssueStatus from 'Issue/IssueStatus';
import IssueTitleLink from 'Issue/IssueTitleLink';
import SeasonIssueNumber from 'Issue/SeasonIssueNumber';
import NewspaperTitleLink from 'Newspaper/NewspaperTitleLink';
import { useSingleNewspaper } from 'Newspaper/useNewspaper';
import { SelectStateInputProps } from 'typings/props';
import styles from './MissingRow.module.css';

interface MissingRowProps {
  id: number;
  newspaperId: number;
  issueFileId?: number;
  seasonNumber: number;
  issueNumber: number;
  absoluteIssueNumber?: number;
  sceneSeasonNumber?: number;
  sceneIssueNumber?: number;
  sceneAbsoluteIssueNumber?: number;
  unverifiedSceneNumbering: boolean;
  airDateUtc?: string;
  lastSearchTime?: string;
  title: string;
  columns: Column[];
}

function MissingRow({
  id,
  newspaperId,
  issueFileId = 0,
  seasonNumber,
  issueNumber,
  absoluteIssueNumber,
  sceneSeasonNumber,
  sceneIssueNumber,
  sceneAbsoluteIssueNumber,
  unverifiedSceneNumbering,
  airDateUtc,
  lastSearchTime,
  title,
  columns,
}: MissingRowProps) {
  const newspaper = useSingleNewspaper(newspaperId);
  const { toggleSelected, useIsSelected } = useSelect<Issue>();
  const isSelected = useIsSelected(id);

  const handleSelectedChange = useCallback(
    ({ id, value, shiftKey = false }: SelectStateInputProps) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [toggleSelected]
  );

  if (!newspaper) {
    return null;
  }

  return (
    <TableRow>
      <TableSelectCell
        id={id}
        isSelected={isSelected}
        onSelectedChange={handleSelectedChange}
      />

      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'newspaper.sortTitle') {
          return (
            <TableRowCell key={name}>
              <NewspaperTitleLink
                newspaperId={newspaper.id}
                titleSlug={newspaper.titleSlug}
                title={newspaper.title}
              />
            </TableRowCell>
          );
        }

        if (name === 'issue') {
          return (
            <TableRowCell key={name} className={styles.issue}>
              <SeasonIssueNumber
                seasonNumber={seasonNumber}
                issueNumber={issueNumber}
                absoluteIssueNumber={absoluteIssueNumber}
                newspaperType={newspaper.newspaperType}
                alternateTitles={newspaper.alternateTitles}
                sceneSeasonNumber={sceneSeasonNumber}
                sceneIssueNumber={sceneIssueNumber}
                sceneAbsoluteIssueNumber={sceneAbsoluteIssueNumber}
                unverifiedSceneNumbering={unverifiedSceneNumbering}
              />
            </TableRowCell>
          );
        }

        if (name === 'issues.title') {
          return (
            <TableRowCell key={name}>
              <IssueTitleLink
                issueId={id}
                newspaperId={newspaper.id}
                issueEntity="wanted.missing"
                issueTitle={title}
              />
            </TableRowCell>
          );
        }

        if (name === 'issues.airDateUtc') {
          return <RelativeDateCell key={name} date={airDateUtc} />;
        }

        if (name === 'issues.lastSearchTime') {
          return (
            <RelativeDateCell
              key={name}
              date={lastSearchTime}
              includeSeconds={true}
            />
          );
        }

        if (name === 'status') {
          return (
            <TableRowCell key={name} className={styles.status}>
              <IssueStatus
                issueId={id}
                issueFileId={issueFileId}
                issueEntity="wanted.missing"
              />
            </TableRowCell>
          );
        }

        if (name === 'actions') {
          return (
            <IssueSearchCell
              key={name}
              issueId={id}
              newspaperId={newspaper.id}
              newspaperTitle={newspaper.title}
              seasonNumber={seasonNumber}
              issueNumber={issueNumber}
              issueTitle={title}
              issueEntity="wanted.missing"
            />
          );
        }

        return null;
      })}
    </TableRow>
  );
}

export default MissingRow;
