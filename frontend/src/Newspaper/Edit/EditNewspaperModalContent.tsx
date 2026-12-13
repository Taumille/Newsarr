import React, { useCallback, useEffect, useMemo, useState } from 'react';
import NewspaperMonitorNewItemsOptionsPopoverContent from 'AddNewspaper/NewspaperMonitorNewItemsOptionsPopoverContent';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputButton from 'Components/Form/FormInputButton';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import PendingChangesModal from 'Components/Modal/PendingChangesModal';
import Popover from 'Components/Tooltip/Popover';
import useModalCloseGuard from 'Helpers/Hooks/useModalCloseGuard';
import { usePendingChangesStore } from 'Helpers/Hooks/usePendingChangesStore';
import usePrevious from 'Helpers/Hooks/usePrevious';
import useUnsavedChanges from 'Helpers/Hooks/useUnsavedChanges';
import {
  icons,
  inputTypes,
  kinds,
  sizes,
  tooltipPositions,
} from 'Helpers/Props';
import MoveNewspaperModal from 'Newspaper/MoveNewspaper/MoveNewspaperModal';
import Newspaper, { Statistics } from 'Newspaper/Newspaper';
import NewspaperMovePending from 'Newspaper/NewspaperMovePending';
import { useSaveNewspaper, useSingleNewspaper } from 'Newspaper/useNewspaper';
import { InputChanged } from 'typings/inputs';
import selectSettings from 'Utilities/selectSettings';
import translate from 'Utilities/String/translate';
import RootFolderModal from './RootFolder/RootFolderModal';
import { RootFolderUpdated } from './RootFolder/RootFolderModalContent';
import styles from './EditNewspaperModalContent.module.css';

export interface EditNewspaperModalContentProps {
  newspaperId: number;
  onModalClose: () => void;
  onDeleteNewspaperPress: () => void;
}

function EditNewspaperModalContent({
  newspaperId,
  onModalClose,
  onDeleteNewspaperPress,
}: EditNewspaperModalContentProps) {
  const newspaper = useSingleNewspaper(newspaperId)!;

  const {
    title,
    monitored,
    monitorNewItems,
    seasonFolder,
    qualityProfileId,
    newspaperType,
    seasonType,
    seasonTypes,
    language,
    path,
    pendingPath,
    tags,
    rootFolderPath: initialRootFolderPath,
    statistics = {} as Statistics,
  } = newspaper;

  const { issueFileCount = 0 } = statistics;

  const { pendingChanges, setPendingChange, hasPendingChanges } =
    usePendingChangesStore<Newspaper>({}, newspaper);
  const { onClose, pendingChangesModalProps } = useUnsavedChanges({
    hasUnsavedChanges: hasPendingChanges,
    onDiscard: onModalClose,
  });

  useModalCloseGuard(onClose);

  const [isRootFolderModalOpen, setIsRootFolderModalOpen] = useState(false);
  const [rootFolderPath, setRootFolderPath] = useState(initialRootFolderPath);
  const isPathChanging = !!(
    pendingChanges.path && path !== pendingChanges.path
  );
  const [isConfirmMoveModalOpen, setIsConfirmMoveModalOpen] = useState(false);

  const { saveNewspaper, isSaving, saveError } = useSaveNewspaper();
  const wasSaving = usePrevious(isSaving);

  const { settings, ...otherSettings } = useMemo(() => {
    return selectSettings(
      {
        monitored,
        monitorNewItems,
        seasonFolder,
        qualityProfileId,
        newspaperType,
        seasonType,
        language,
        path,
        tags,
      },
      pendingChanges,
      saveError
    );
  }, [
    monitored,
    monitorNewItems,
    seasonFolder,
    qualityProfileId,
    newspaperType,
    seasonType,
    language,
    path,
    tags,
    pendingChanges,
    saveError,
  ]);

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged) => {
      // @ts-expect-error name needs to be keyof Newspaper
      setPendingChange(name, value);
    },
    [setPendingChange]
  );

  const handleRootFolderPress = useCallback(() => {
    setIsRootFolderModalOpen(true);
  }, []);

  const handleRootFolderModalClose = useCallback(() => {
    setIsRootFolderModalOpen(false);
  }, []);

  const handleRootFolderChange = useCallback(
    ({
      path: newPath,
      rootFolderPath: newRootFolderPath,
    }: RootFolderUpdated) => {
      setIsRootFolderModalOpen(false);
      setRootFolderPath(newRootFolderPath);
      handleInputChange({ name: 'path', value: newPath });
    },
    [handleInputChange]
  );

  const handleCancelPress = useCallback(() => {
    setIsConfirmMoveModalOpen(false);
  }, []);

  const handleSavePress = useCallback(() => {
    if (isPathChanging && !isConfirmMoveModalOpen) {
      setIsConfirmMoveModalOpen(true);
    } else {
      setIsConfirmMoveModalOpen(false);

      saveNewspaper({
        ...newspaper,
        ...pendingChanges,
      });
    }
  }, [
    newspaper,
    isPathChanging,
    isConfirmMoveModalOpen,
    pendingChanges,
    saveNewspaper,
  ]);

  const handleMoveNewspaperPress = useCallback(() => {
    setIsConfirmMoveModalOpen(false);

    saveNewspaper(
      {
        ...newspaper,
        ...pendingChanges,
      },
      true
    );
  }, [newspaper, pendingChanges, saveNewspaper]);

  useEffect(() => {
    if (!isSaving && wasSaving && !saveError) {
      onModalClose();
    }
  }, [isSaving, wasSaving, saveError, onModalClose]);

  return (
    <ModalContent onModalClose={onClose}>
      <ModalHeader>{translate('EditNewspaperModalHeader', { title })}</ModalHeader>

      <ModalBody>
        <Form {...otherSettings}>
          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('Monitored')}</FormLabel>

            <FormInputHelpText text={translate('MonitoredIssuesHelpText')} />
            <FormInput
              type={inputTypes.CHECK}
              name="monitored"
              {...settings.monitored}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>
              {translate('MonitorNewSeasons')}
              <Popover
                anchor={<Icon className={styles.labelIcon} name={icons.INFO} />}
                title={translate('MonitorNewSeasons')}
                body={<NewspaperMonitorNewItemsOptionsPopoverContent />}
                position={tooltipPositions.RIGHT}
              />
            </FormLabel>

            <FormInputHelpText text={translate('MonitorNewSeasonsHelpText')} />
            <FormInput
              type={inputTypes.MONITOR_NEW_ITEMS_SELECT}
              name="monitorNewItems"
              {...settings.monitorNewItems}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('UseSeasonFolder')}</FormLabel>

            <FormInputHelpText text={translate('UseSeasonFolderHelpText')} />
            <FormInput
              type={inputTypes.CHECK}
              name="seasonFolder"
              {...settings.seasonFolder}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('QualityProfile')}</FormLabel>

            <FormInput
              type={inputTypes.QUALITY_PROFILE_SELECT}
              name="qualityProfileId"
              {...settings.qualityProfileId}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('NewspaperType')}</FormLabel>

            <FormInputHelpText text={translate('NewspaperTypesHelpText')} />
            <FormInput
              type={inputTypes.SERIES_TYPE_SELECT}
              name="newspaperType"
              {...settings.newspaperType}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('Language')}</FormLabel>

            <FormInputHelpText text={translate('NewspaperLanguageHelpText')} />
            <FormInput
              type={inputTypes.LANGUAGE_SELECT}
              name="language"
              {...settings.language}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('SeasonType')}</FormLabel>

            <FormInputHelpText text={translate('SeasonTypeHelpText')} />
            <FormInputHelpText
              text={
                !seasonTypes.length || issueFileCount > 0
                  ? translate('SeasonTypeHelpTextWarning')
                  : undefined
              }
              isWarning={true}
            />
            <FormInput
              type={inputTypes.SEASON_TYPE_SELECT}
              name="seasonType"
              {...settings.seasonType}
              seasonTypes={seasonTypes}
              isDisabled={!seasonTypes.length || issueFileCount > 0}
              includeNoChange={false}
              includeMixed={false}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>
              {translate('Path')}

              {pendingPath ? (
                <NewspaperMovePending
                  className={styles.labelIcon}
                  pendingPath={pendingPath}
                />
              ) : null}
            </FormLabel>

            <FormInput
              type={inputTypes.PATH}
              name="path"
              {...settings.path}
              buttons={[
                <FormInputButton
                  key="fileBrowser"
                  kind={kinds.DEFAULT}
                  title={translate('RootFolder')}
                  onPress={handleRootFolderPress}
                >
                  <Icon name={icons.ROOT_FOLDER} />
                </FormInputButton>,
              ]}
              includeFiles={false}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('Tags')}</FormLabel>

            <FormInput
              type={inputTypes.TAG}
              name="tags"
              {...settings.tags}
              onChange={handleInputChange}
            />
          </FormRow>
        </Form>
      </ModalBody>

      <ModalFooter>
        <Button
          className={styles.deleteButton}
          kind={kinds.DANGER}
          onPress={onDeleteNewspaperPress}
        >
          {translate('Delete')}
        </Button>

        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <SpinnerErrorButton
          error={saveError}
          isSpinning={isSaving}
          onPress={handleSavePress}
        >
          {translate('Save')}
        </SpinnerErrorButton>
      </ModalFooter>

      <RootFolderModal
        isOpen={isRootFolderModalOpen}
        newspaperId={newspaperId}
        languageId={settings.language.value.id}
        rootFolderPath={rootFolderPath}
        onSavePress={handleRootFolderChange}
        onModalClose={handleRootFolderModalClose}
      />

      <MoveNewspaperModal
        originalPath={path}
        destinationPath={pendingChanges.path}
        isOpen={isConfirmMoveModalOpen}
        onModalClose={handleCancelPress}
        onSavePress={handleSavePress}
        onMoveNewspaperPress={handleMoveNewspaperPress}
      />

      <PendingChangesModal {...pendingChangesModalProps} />
    </ModalContent>
  );
}

export default EditNewspaperModalContent;
