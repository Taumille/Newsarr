import React, { useCallback, useState } from 'react';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import InlineMarkdown from 'Components/Markdown/InlineMarkdown';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { icons, inputTypes, kinds } from 'Helpers/Props';
import { Statistics } from 'Newspaper/Newspaper';
import {
  setNewspaperDeleteOptions,
  useNewspaperDeleteOptions,
} from 'Newspaper/newspaperOptionsStore';
import { useDeleteNewspaper, useSingleNewspaper } from 'Newspaper/useNewspaper';
import { CheckInputChanged } from 'typings/inputs';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './DeleteNewspaperModalContent.module.css';

export interface DeleteNewspaperModalContentProps {
  newspaperId: number;
  onModalClose: () => void;
}

function DeleteNewspaperModalContent({
  newspaperId,
  onModalClose,
}: DeleteNewspaperModalContentProps) {
  const {
    title,
    path,
    statistics = {} as Statistics,
  } = useSingleNewspaper(newspaperId)!;

  const { addImportListExclusion } = useNewspaperDeleteOptions();
  const { issueFileCount = 0, sizeOnDisk = 0 } = statistics;
  const [deleteFiles, setDeleteFiles] = useState(false);

  const { deleteNewspaper } = useDeleteNewspaper(newspaperId, {
    deleteFiles,
    addImportListExclusion,
  });

  const handleDeleteFilesChange = useCallback(
    ({ value }: CheckInputChanged) => {
      setDeleteFiles(value);
    },
    []
  );

  const handleDeleteNewspaperConfirmed = useCallback(() => {
    deleteNewspaper();

    onModalClose();
  }, [deleteNewspaper, onModalClose]);

  const handleDeleteOptionChange = useCallback(
    ({ name, value }: CheckInputChanged) => {
      setNewspaperDeleteOptions({ [name]: value });
    },
    []
  );

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('DeleteNewspaperModalHeader', { title })}
      </ModalHeader>

      <ModalBody>
        <div className={styles.pathContainer}>
          <Icon className={styles.pathIcon} name={icons.FOLDER} />

          {path}
        </div>

        <FormRow>
          <FormLabel>{translate('AddListExclusion')}</FormLabel>

          <FormInputHelpText
            text={translate('AddListExclusionSingleNewspaperHelpText')}
          />
          <FormInput
            type={inputTypes.CHECK}
            name="addImportListExclusion"
            value={addImportListExclusion}
            onChange={handleDeleteOptionChange}
          />
        </FormRow>

        <FormRow>
          <FormLabel>
            {issueFileCount === 0
              ? translate('DeleteNewspaperFolder')
              : translate('DeleteIssuesFiles', { issueFileCount })}
          </FormLabel>

          <FormInputHelpText
            text={
              issueFileCount === 0
                ? translate('DeleteNewspaperFolderHelpText')
                : translate('DeleteIssuesFilesHelpText')
            }
          />
          <FormInput
            type={inputTypes.CHECK}
            name="deleteFiles"
            value={deleteFiles}
            kind={kinds.DANGER}
            onChange={handleDeleteFilesChange}
          />
        </FormRow>

        {deleteFiles ? (
          <div className={styles.deleteFilesMessage}>
            <div>
              <InlineMarkdown
                data={translate('DeleteNewspaperFolderConfirmation', { path })}
                blockClassName={styles.folderPath}
              />
            </div>

            {issueFileCount ? (
              <div className={styles.deleteCount}>
                {translate('DeleteNewspaperFolderIssueCount', {
                  issueFileCount,
                  size: formatBytes(sizeOnDisk),
                })}
              </div>
            ) : null}
          </div>
        ) : null}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Close')}</Button>

        <Button kind={kinds.DANGER} onPress={handleDeleteNewspaperConfirmed}>
          {translate('Delete')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default DeleteNewspaperModalContent;
