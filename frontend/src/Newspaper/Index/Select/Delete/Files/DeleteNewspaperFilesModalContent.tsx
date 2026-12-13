import React, { useCallback } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import NewspaperDeleteList from '../NewspaperDeleteList';
import useSelectedNewspaperStats from '../useSelectedNewspaperStats';
import styles from './DeleteNewspaperFilesModalContent.module.css';

export interface DeleteNewspaperFilesModalContentProps {
  onModalClose(): void;
}

function DeleteNewspaperFilesModalContent({
  onModalClose,
}: DeleteNewspaperFilesModalContentProps) {
  const { newspaper, newspaperIds, totalIssueFileCount, totalSizeOnDisk } =
    useSelectedNewspaperStats();
  const executeCommand = useExecuteCommand();

  const onDeleteNewspaperConfirmed = useCallback(() => {
    executeCommand({
      name: CommandNames.DeleteNewspaperFiles,
      newspaperIds,
    });

    onModalClose();
  }, [newspaperIds, executeCommand, onModalClose]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('DeleteSelectedNewspaperFiles')}</ModalHeader>

      <ModalBody>
        <div className={styles.message}>
          {translate('DeleteNewspaperFilesConfirmation', {
            count: newspaper.length,
          })}
        </div>

        <NewspaperDeleteList
          newspaper={newspaper}
          showFileDetails={true}
          totalIssueFileCount={totalIssueFileCount}
          totalSizeOnDisk={totalSizeOnDisk}
          styles={styles}
        />
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <Button kind={kinds.DANGER} onPress={onDeleteNewspaperConfirmed}>
          {translate('Delete')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default DeleteNewspaperFilesModalContent;
