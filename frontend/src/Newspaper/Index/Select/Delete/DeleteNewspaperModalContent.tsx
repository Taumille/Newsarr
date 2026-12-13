import React, { useCallback, useState } from 'react';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { inputTypes, kinds } from 'Helpers/Props';
import {
  setNewspaperDeleteOptions,
  useNewspaperDeleteOptions,
} from 'Newspaper/newspaperOptionsStore';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import NewspaperDeleteList from './NewspaperDeleteList';
import useSelectedNewspaperStats from './useSelectedNewspaperStats';
import styles from './DeleteNewspaperModalContent.module.css';

export interface DeleteNewspaperPayload {
  deleteFiles: boolean;
  addImportListExclusion: boolean;
}

export interface DeleteNewspaperModalContentProps {
  onDeletePress(payload: DeleteNewspaperPayload): void;
  onModalClose(): void;
}

function DeleteNewspaperModalContent({
  onDeletePress,
  onModalClose,
}: DeleteNewspaperModalContentProps) {
  const { addImportListExclusion } = useNewspaperDeleteOptions();
  const [deleteFiles, setDeleteFiles] = useState(false);
  const { newspaper, totalIssueFileCount, totalSizeOnDisk } =
    useSelectedNewspaperStats();

  const onDeleteFilesChange = useCallback(
    ({ value }: InputChanged<boolean>) => {
      setDeleteFiles(value);
    },
    [setDeleteFiles]
  );

  const onDeleteOptionChange = useCallback(
    ({ name, value }: { name: string; value: boolean }) => {
      setNewspaperDeleteOptions({
        [name]: value,
      });
    },
    []
  );

  const onDeleteNewspaperConfirmed = useCallback(() => {
    setDeleteFiles(false);

    onDeletePress({
      deleteFiles,
      addImportListExclusion,
    });
  }, [deleteFiles, addImportListExclusion, setDeleteFiles, onDeletePress]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('DeleteSelectedNewspaper')}</ModalHeader>
      <ModalBody>
        <div>
          <FormRow>
            <FormLabel>{translate('AddListExclusion')}</FormLabel>
            <FormInputHelpText
              text={translate('AddListExclusionNewspaperHelpText')}
            />
            <FormInput
              type={inputTypes.CHECK}
              name="addImportListExclusion"
              value={addImportListExclusion}
              onChange={onDeleteOptionChange}
            />
          </FormRow>

          <FormRow>
            <FormLabel>
              {newspaper.length > 1
                ? translate('DeleteNewspaperFolders')
                : translate('DeleteNewspaperFolder')}
            </FormLabel>
            <FormInputHelpText
              text={
                newspaper.length > 1
                  ? translate('DeleteNewspaperFoldersHelpText')
                  : translate('DeleteNewspaperFolderHelpText')
              }
            />
            <FormInput
              type={inputTypes.CHECK}
              name="deleteFiles"
              value={deleteFiles}
              kind="danger"
              onChange={onDeleteFilesChange}
            />
          </FormRow>
        </div>

        <div className={styles.message}>
          {deleteFiles
            ? translate('DeleteNewspaperFolderCountWithFilesConfirmation', {
                count: newspaper.length,
              })
            : translate('DeleteNewspaperFolderCountConfirmation', {
                count: newspaper.length,
              })}
        </div>

        <NewspaperDeleteList
          newspaper={newspaper}
          showFileDetails={deleteFiles}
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

export default DeleteNewspaperModalContent;
