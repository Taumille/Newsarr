import React, { useCallback, useEffect, useState } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting } from 'Commands/useCommands';
import SpinnerButton from 'Components/Link/SpinnerButton';
import PageContentFooter from 'Components/Page/PageContentFooter';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { kinds } from 'Helpers/Props';
import Newspaper from 'Newspaper/Newspaper';
import {
  useBulkDeleteNewspaper,
  useSaveNewspaperEditor,
  useUpdateNewspaperMonitor,
} from 'Newspaper/useNewspaper';
import translate from 'Utilities/String/translate';
import DeleteNewspaperModal from './Delete/DeleteNewspaperModal';
import { DeleteNewspaperPayload } from './Delete/DeleteNewspaperModalContent';
import DeleteNewspaperFilesModal from './Delete/Files/DeleteNewspaperFilesModal';
import EditNewspaperModal from './Edit/EditNewspaperModal';
import OrganizeNewspaperModal from './Organize/OrganizeNewspaperModal';
import ChangeMonitoringModal from './SeasonPass/ChangeMonitoringModal';
import TagsModal from './Tags/TagsModal';
import styles from './NewspaperIndexSelectFooter.module.css';

interface SavePayload {
  monitored?: boolean;
  qualityProfileId?: number;
  newspaperType?: string;
  seasonFolder?: boolean;
  rootFolderPath?: string;
  moveFiles?: boolean;
}

function NewspaperIndexSelectFooter() {
  const { saveNewspaperEditor, isSavingNewspaperEditor } = useSaveNewspaperEditor();
  const { updateNewspaperMonitor, isUpdatingNewspaperMonitor } =
    useUpdateNewspaperMonitor();
  const { bulkDeleteNewspaper, isBulkDeleting, bulkDeleteError } =
    useBulkDeleteNewspaper();
  const isDeleteFilesCommandExecuting = useCommandExecuting(
    CommandNames.DeleteNewspaperFiles
  );

  const isOrganizingNewspaper = useCommandExecuting(CommandNames.RenameNewspaper);

  const isSaving = isSavingNewspaperEditor || isUpdatingNewspaperMonitor;
  const isDeleting = isBulkDeleting;
  const deleteError = bulkDeleteError;

  const [isEditModalOpen, setIsEditModalOpen] = useState(false);
  const [isOrganizeModalOpen, setIsOrganizeModalOpen] = useState(false);
  const [isTagsModalOpen, setIsTagsModalOpen] = useState(false);
  const [isMonitoringModalOpen, setIsMonitoringModalOpen] = useState(false);
  const [isDeleteModalOpen, setIsDeleteModalOpen] = useState(false);
  const [isDeleteFilesModalOpen, setIsDeleteFilesModalOpen] = useState(false);
  const [isSavingNewspaper, setIsSavingNewspaper] = useState(false);
  const [isSavingTags, setIsSavingTags] = useState(false);
  const [isSavingMonitoring, setIsSavingMonitoring] = useState(false);
  const previousIsDeleting = usePrevious(isDeleting);
  const { selectedCount, unselectAll, useSelectedIds } = useSelect<Newspaper>();
  const newspaperIds = useSelectedIds();

  const onEditPress = useCallback(() => {
    setIsEditModalOpen(true);
  }, [setIsEditModalOpen]);

  const onEditModalClose = useCallback(() => {
    setIsEditModalOpen(false);
  }, [setIsEditModalOpen]);

  const onSavePress = useCallback(
    (payload: SavePayload) => {
      setIsSavingNewspaper(true);
      setIsEditModalOpen(false);

      saveNewspaperEditor({
        ...payload,
        newspaperIds,
      });
    },
    [newspaperIds, saveNewspaperEditor]
  );

  const onOrganizePress = useCallback(() => {
    setIsOrganizeModalOpen(true);
  }, [setIsOrganizeModalOpen]);

  const onOrganizeModalClose = useCallback(() => {
    setIsOrganizeModalOpen(false);
  }, [setIsOrganizeModalOpen]);

  const onTagsPress = useCallback(() => {
    setIsTagsModalOpen(true);
  }, [setIsTagsModalOpen]);

  const onTagsModalClose = useCallback(() => {
    setIsTagsModalOpen(false);
  }, [setIsTagsModalOpen]);

  const onApplyTagsPress = useCallback(
    (tags: number[], applyTags: string) => {
      setIsSavingTags(true);
      setIsTagsModalOpen(false);

      saveNewspaperEditor({
        newspaperIds,
        tags,
        applyTags,
      });
    },
    [newspaperIds, saveNewspaperEditor]
  );

  const onMonitoringPress = useCallback(() => {
    setIsMonitoringModalOpen(true);
  }, [setIsMonitoringModalOpen]);

  const onMonitoringClose = useCallback(() => {
    setIsMonitoringModalOpen(false);
  }, [setIsMonitoringModalOpen]);

  const onMonitoringSavePress = useCallback(
    (monitor: string) => {
      setIsSavingMonitoring(true);
      setIsMonitoringModalOpen(false);

      updateNewspaperMonitor({
        newspaper: newspaperIds.map((id) => ({ id })),
        monitoringOptions: { monitor },
      });
    },
    [newspaperIds, updateNewspaperMonitor]
  );

  const onDeletePress = useCallback(() => {
    setIsDeleteModalOpen(true);
  }, [setIsDeleteModalOpen]);

  const onDeleteModalClose = useCallback(() => {
    setIsDeleteModalOpen(false);
  }, []);

  const onDeleteNewspaperPress = useCallback(
    (payload: DeleteNewspaperPayload) => {
      setIsDeleteModalOpen(false);

      bulkDeleteNewspaper({
        ...payload,
        newspaperIds,
      });
    },
    [newspaperIds, bulkDeleteNewspaper]
  );

  const onDeleteFilesPress = useCallback(() => {
    setIsDeleteFilesModalOpen(true);
  }, []);

  const onDeleteFilesModalClose = useCallback(() => {
    setIsDeleteFilesModalOpen(false);
  }, []);

  useEffect(() => {
    if (!isSaving) {
      setIsSavingNewspaper(false);
      setIsSavingTags(false);
      setIsSavingMonitoring(false);
    }
  }, [isSaving]);

  useEffect(() => {
    if (previousIsDeleting && !isDeleting && !deleteError) {
      unselectAll();
    }
  }, [previousIsDeleting, isDeleting, deleteError, unselectAll]);

  const anySelected = selectedCount > 0;

  return (
    <PageContentFooter className={styles.footer}>
      <div className={styles.buttons}>
        <div className={styles.actionButtons}>
          <SpinnerButton
            isSpinning={isSaving && isSavingNewspaper}
            isDisabled={!anySelected || isOrganizingNewspaper}
            onPress={onEditPress}
          >
            {translate('Edit')}
          </SpinnerButton>

          <SpinnerButton
            kind={kinds.WARNING}
            isSpinning={isOrganizingNewspaper}
            isDisabled={!anySelected || isOrganizingNewspaper}
            onPress={onOrganizePress}
          >
            {translate('RenameFiles')}
          </SpinnerButton>

          <SpinnerButton
            isSpinning={isSaving && isSavingTags}
            isDisabled={!anySelected || isOrganizingNewspaper}
            onPress={onTagsPress}
          >
            {translate('SetTags')}
          </SpinnerButton>

          <SpinnerButton
            isSpinning={isSaving && isSavingMonitoring}
            isDisabled={!anySelected || isOrganizingNewspaper}
            onPress={onMonitoringPress}
          >
            {translate('UpdateMonitoring')}
          </SpinnerButton>
        </div>

        <div className={styles.deleteButtons}>
          <SpinnerButton
            kind={kinds.DANGER}
            isSpinning={isDeleting}
            isDisabled={!anySelected || isDeleting}
            onPress={onDeletePress}
          >
            {translate('Delete')}
          </SpinnerButton>

          <SpinnerButton
            kind={kinds.DANGER}
            isSpinning={isDeleteFilesCommandExecuting}
            isDisabled={!anySelected || isDeleteFilesCommandExecuting}
            onPress={onDeleteFilesPress}
          >
            {translate('DeleteFiles')}
          </SpinnerButton>
        </div>
      </div>

      <div className={styles.selected}>
        {translate('CountNewspaperSelected', { count: selectedCount })}
      </div>

      <EditNewspaperModal
        isOpen={isEditModalOpen}
        onSavePress={onSavePress}
        onModalClose={onEditModalClose}
      />

      <TagsModal
        isOpen={isTagsModalOpen}
        onApplyTagsPress={onApplyTagsPress}
        onModalClose={onTagsModalClose}
      />

      <ChangeMonitoringModal
        isOpen={isMonitoringModalOpen}
        onSavePress={onMonitoringSavePress}
        onModalClose={onMonitoringClose}
      />

      <OrganizeNewspaperModal
        isOpen={isOrganizeModalOpen}
        onModalClose={onOrganizeModalClose}
      />

      <DeleteNewspaperModal
        isOpen={isDeleteModalOpen}
        onDeletePress={onDeleteNewspaperPress}
        onModalClose={onDeleteModalClose}
      />

      <DeleteNewspaperFilesModal
        isOpen={isDeleteFilesModalOpen}
        onModalClose={onDeleteFilesModalClose}
      />
    </PageContentFooter>
  );
}

export default NewspaperIndexSelectFooter;
