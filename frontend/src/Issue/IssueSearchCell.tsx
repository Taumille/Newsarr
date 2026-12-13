import React, { useCallback } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import IconButton from 'Components/Link/IconButton';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import { IssueEntity } from 'Issue/useIssue';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { icons } from 'Helpers/Props';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import IssueDetailsModal from './IssueDetailsModal';
import styles from './IssueSearchCell.module.css';

interface IssueSearchCellProps {
  issueId: number;
  issueEntity: IssueEntity;
  newspaperId: number;
  newspaperTitle: string;
  seasonNumber: number;
  issueNumber: number;
  issueTitle: string;
}

function IssueSearchCell({
  issueId,
  issueEntity,
  newspaperId,
  newspaperTitle,
  seasonNumber,
  issueNumber,
  issueTitle,
}: IssueSearchCellProps) {
  const isSearching = useCommandExecuting(CommandNames.IssueSearch, {
    issueIds: [issueId],
  });

  const executeCommand = useExecuteCommand();

  const [isDetailsModalOpen, setDetailsModalOpen, setDetailsModalClosed] =
    useModalOpenState(false);

  const issue = `${seasonNumber}x${padNumber(issueNumber, 2)}`;
  const automaticSearchLabel = translate('AutomaticSearchForIssue', {
    newspaperTitle,
    issue,
    issueTitle,
  });
  const interactiveSearchLabel = translate('InteractiveSearchForIssue', {
    newspaperTitle,
    issue,
    issueTitle,
  });

  const handleSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.IssueSearch,
      issueIds: [issueId],
    });
  }, [issueId, executeCommand]);

  return (
    <TableRowCell className={styles.issueSearchCell}>
      <SpinnerIconButton
        name={icons.SEARCH}
        isSpinning={isSearching}
        title={automaticSearchLabel}
        aria-label={automaticSearchLabel}
        onPress={handleSearchPress}
      />

      <IconButton
        name={icons.INTERACTIVE}
        title={interactiveSearchLabel}
        aria-label={interactiveSearchLabel}
        onPress={setDetailsModalOpen}
      />

      <IssueDetailsModal
        isOpen={isDetailsModalOpen}
        issueId={issueId}
        issueEntity={issueEntity}
        newspaperId={newspaperId}
        issueTitle={issueTitle}
        selectedTab="search"
        startInteractiveSearch={true}
        onModalClose={setDetailsModalClosed}
      />
    </TableRowCell>
  );
}

export default IssueSearchCell;
