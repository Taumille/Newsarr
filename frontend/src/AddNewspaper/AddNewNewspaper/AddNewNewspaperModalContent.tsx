import React, { useCallback, useEffect, useMemo, useState } from 'react';
import AddNewspaper from 'AddNewspaper/AddNewspaper';
import {
  AddNewspaperOptions,
  setAddNewspaperOption,
  useAddNewspaperOptions,
} from 'AddNewspaper/addNewspaperOptionsStore';
import NewspaperMonitoringOptionsPopoverContent from 'AddNewspaper/NewspaperMonitoringOptionsPopoverContent';
import NewspaperTypePopoverContent from 'AddNewspaper/NewspaperTypePopoverContent';
import { useAppDimension } from 'App/appStore';
import CheckInput from 'Components/Form/CheckInput';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { LanguageSelectInputOnChangeProps } from 'Components/Form/Select/LanguageSelectInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Popover from 'Components/Tooltip/Popover';
import { icons, inputTypes, kinds, tooltipPositions } from 'Helpers/Props';
import Language, { DEFAULT_LANGUAGE } from 'Language/Language';
import { useLanguageById } from 'Language/useLanguages';
import { NewspaperType } from 'Newspaper/Newspaper';
import NewspaperPoster from 'Newspaper/NewspaperPoster';
import { useMetadataSourceSettingsValues } from 'Settings/MetadataSource/useMetadataSourceSettings';
import { useIsWindows } from 'System/Status/useSystemStatus';
import { InputChanged } from 'typings/inputs';
import selectSettings from 'Utilities/selectSettings';
import translate from 'Utilities/String/translate';
import { useAddNewspaper } from './useAddNewspaper';
import styles from './AddNewNewspaperModalContent.module.css';

export interface AddNewNewspaperModalContentProps {
  newspaper: AddNewspaper;
  initialNewspaperType: NewspaperType;
  onModalClose: () => void;
}

function AddNewNewspaperModalContent({
  newspaper,
  initialNewspaperType,
  onModalClose,
}: AddNewNewspaperModalContentProps) {
  const {
    title: lookupTitle,
    originalTitle,
    year,
    overview: lookupOverview,
    images,
    seasonTypes,
    translations,
    folder: originalFolder,
    folders,
  } = newspaper;
  const options = useAddNewspaperOptions();
  const { preferredMetadataLanguage } = useMetadataSourceSettingsValues();
  const resolvedLanguage = useLanguageById(preferredMetadataLanguage);
  const [language, setLanguage] = useState<Language>(
    resolvedLanguage ?? DEFAULT_LANGUAGE
  );

  useEffect(() => {
    if (resolvedLanguage) {
      setLanguage(resolvedLanguage);
    }
  }, [resolvedLanguage]);

  const handleLanguageChange = useCallback(
    ({ value }: LanguageSelectInputOnChangeProps) => {
      setLanguage(value as Language);
    },
    []
  );

  const isSmallScreen = useAppDimension('isSmallScreen');
  const isWindows = useIsWindows();

  const { isAdding, addError, addNewspaper } = useAddNewspaper();

  const { settings, validationErrors, validationWarnings } = useMemo(() => {
    return selectSettings(options, {}, addError);
  }, [options, addError]);

  const [newspaperType, setNewspaperType] = useState<NewspaperType>(
    initialNewspaperType === 'standard'
      ? settings.newspaperType.value
      : initialNewspaperType
  );
  const [seasonType, setSeasonType] = useState(
    () =>
      seasonTypes.find((s) => s.type === 'official')?.type ??
      seasonTypes[0]?.type ??
      'official'
  );

  const {
    monitor,
    qualityProfileId,
    rootFolderPath,
    searchForCutoffUnmetIssues,
    searchForMissingIssues,
    seasonFolder,
    newspaperType: newspaperTypeSetting,
    tags,
  } = settings;

  const translation = translations.find((t) => t.language.id === language.id);
  const title = translation?.title ?? originalTitle ?? lookupTitle;
  const overview = translation?.overview ?? lookupOverview;
  const folder =
    folders.find((f) => f.language.id === language.id)?.folder ??
    originalFolder;

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged<string | number | boolean | number[]>) => {
      setAddNewspaperOption(name as keyof AddNewspaperOptions, value);
    },
    []
  );

  const handleSeasonTypeChange = useCallback(
    ({ value }: InputChanged<string>) => {
      setSeasonType(value);
    },
    []
  );

  const handleQualityProfileIdChange = useCallback(
    ({ value }: InputChanged<string | number>) => {
      setAddNewspaperOption('qualityProfileId', value as number);
    },
    []
  );

  const handleAddNewspaperPress = useCallback(() => {
    addNewspaper({
      ...newspaper,
      rootFolderPath: rootFolderPath.value,
      addOptions: {
        monitor: monitor.value,
        searchForMissingIssues: searchForMissingIssues.value,
        searchForCutoffUnmetIssues: searchForCutoffUnmetIssues.value,
      },
      qualityProfileId: qualityProfileId.value,
      newspaperType,
      seasonType,
      language,
      seasonFolder: seasonFolder.value,
      tags: tags.value,
    });
  }, [
    newspaper,
    newspaperType,
    seasonType,
    rootFolderPath,
    language,
    monitor,
    qualityProfileId,
    seasonFolder,
    searchForMissingIssues,
    searchForCutoffUnmetIssues,
    tags,
    addNewspaper,
  ]);

  useEffect(() => {
    setNewspaperType(newspaperTypeSetting.value);
  }, [newspaperTypeSetting]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {title}

        {!title.includes(String(year)) && year ? (
          <span className={styles.year}>({year})</span>
        ) : null}
      </ModalHeader>

      <ModalBody>
        <div className={styles.container}>
          {isSmallScreen ? null : (
            <NewspaperPoster
              className={styles.poster}
              images={images}
              size={250}
              lazy={false}
              title={title}
            />
          )}

          <div className={styles.info}>
            {overview ? <p className={styles.intro}>{overview}</p> : null}

            <Form
              validationErrors={validationErrors}
              validationWarnings={validationWarnings}
            >
              <FormRow>
                <FormLabel>{translate('RootFolder')}</FormLabel>
                <FormInputHelpText
                  text={translate('AddNewNewspaperRootFolderHelpText', {
                    folder,
                  })}
                />
                <FormInput
                  type={inputTypes.ROOT_FOLDER_SELECT}
                  name="rootFolderPath"
                  valueOptions={{
                    newspaperFolder: folder,
                    isWindows,
                  }}
                  selectedValueOptions={{
                    newspaperFolder: folder,
                    isWindows,
                  }}
                  onChange={handleInputChange}
                  {...rootFolderPath}
                />
              </FormRow>

              <FormRow>
                <FormLabel>{translate('Tags')}</FormLabel>

                <FormInput
                  type={inputTypes.TAG}
                  name="tags"
                  onChange={handleInputChange}
                  {...tags}
                />
              </FormRow>

              <FormRow>
                <FormLabel>
                  {translate('Monitor')}

                  <Popover
                    anchor={
                      <Icon className={styles.labelIcon} name={icons.INFO} />
                    }
                    title={translate('MonitoringOptions')}
                    body={<NewspaperMonitoringOptionsPopoverContent />}
                    position={tooltipPositions.RIGHT}
                  />
                </FormLabel>

                <FormInput
                  type={inputTypes.MONITOR_EPISODES_SELECT}
                  name="monitor"
                  onChange={handleInputChange}
                  {...monitor}
                />
              </FormRow>

              <FormRow>
                <FormLabel>{translate('SeasonFolder')}</FormLabel>

                <FormInput
                  type={inputTypes.CHECK}
                  name="seasonFolder"
                  onChange={handleInputChange}
                  {...seasonFolder}
                />
              </FormRow>

              <FormRow>
                <FormLabel>{translate('QualityProfile')}</FormLabel>

                <FormInput
                  type={inputTypes.QUALITY_PROFILE_SELECT}
                  name="qualityProfileId"
                  onChange={handleQualityProfileIdChange}
                  {...qualityProfileId}
                />
              </FormRow>

              <FormRow>
                <FormLabel>
                  {translate('NewspaperType')}

                  <Popover
                    anchor={
                      <Icon className={styles.labelIcon} name={icons.INFO} />
                    }
                    title={translate('NewspaperTypes')}
                    body={<NewspaperTypePopoverContent />}
                    position={tooltipPositions.RIGHT}
                  />
                </FormLabel>
                <FormInputHelpText text={translate('NewspaperTypesHelpText')} />
                <FormInput
                  type={inputTypes.SERIES_TYPE_SELECT}
                  name="newspaperType"
                  onChange={handleInputChange}
                  {...newspaperTypeSetting}
                  value={newspaperType}
                />
              </FormRow>

              <FormRow>
                <FormLabel>{translate('Language')}</FormLabel>

                <FormInputHelpText text={translate('NewspaperLanguageHelpText')} />
                <FormInput
                  type={inputTypes.LANGUAGE_SELECT}
                  name="language"
                  value={language}
                  includeAny={false}
                  onChange={handleLanguageChange}
                />
              </FormRow>

              <FormRow>
                <FormLabel>{translate('SeasonType')}</FormLabel>

                <FormInputHelpText text={translate('SeasonTypeHelpText')} />
                <FormInput
                  type={inputTypes.SEASON_TYPE_SELECT}
                  name="seasonType"
                  value={seasonType}
                  seasonTypes={seasonTypes}
                  includeNoChange={false}
                  includeMixed={false}
                  onChange={handleSeasonTypeChange}
                />
              </FormRow>
            </Form>
          </div>
        </div>
      </ModalBody>

      <ModalFooter className={styles.modalFooter}>
        <div className={styles.searchOptions}>
          <span className={styles.searchLabel}>{translate('Search')}</span>

          <CheckInput
            containerClassName={styles.searchOption}
            name="searchForMissingIssues"
            helpText={translate('Missing')}
            onChange={handleInputChange}
            {...searchForMissingIssues}
          />

          <CheckInput
            containerClassName={styles.searchOption}
            name="searchForCutoffUnmetIssues"
            helpText={translate('CutoffUnmet')}
            onChange={handleInputChange}
            {...searchForCutoffUnmetIssues}
          />
        </div>

        <div className={styles.actions}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <SpinnerErrorButton
            className={styles.addButton}
            kind={kinds.PRIMARY}
            isSpinning={isAdding}
            error={addError}
            onPress={handleAddNewspaperPress}
          >
            {translate('AddNewspaperWithTitle', { title })}
          </SpinnerErrorButton>
        </div>
      </ModalFooter>
    </ModalContent>
  );
}

export default AddNewNewspaperModalContent;
