import React, { useCallback, useEffect, useState } from 'react';
import Alert from 'Components/Alert';
import FieldSet from 'Components/FieldSet';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputButton from 'Components/Form/FormInputButton';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import useDebounce from 'Helpers/Hooks/useDebounce';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { inputTypes, kinds, sizes } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import NamingModal, { NamingModalOptions } from './NamingModal';
import {
  NamingSettingsModel,
  useManageNamingSettings,
  useNamingExamples,
} from './useNamingSettings';
import styles from './Naming.module.css';

interface NamingProps {
  setChildSave: (saveCallback: () => void) => void;
  onChildStateChange: (state: {
    isSaving: boolean;
    hasPendingChanges: boolean;
  }) => void;
}

function Naming({ setChildSave, onChildStateChange }: NamingProps) {
  const {
    settings,
    updateSetting,
    isFetching,
    error,
    hasSettings,
    hasPendingChanges,
    isSaving,
    saveSettings,
  } = useManageNamingSettings();

  const debouncedSettings = useDebounce(settings, 300);
  const { examples } = useNamingExamples(debouncedSettings);
  const examplesPopulated = !!examples;

  const [isNamingModalOpen, setNamingModalOpen, setNamingModalClosed] =
    useModalOpenState(false);
  const [namingModalOptions, setNamingModalOptions] =
    useState<NamingModalOptions | null>(null);

  const handleInputChange = useCallback(
    (change: InputChanged) => {
      const key = change.name as keyof NamingSettingsModel;

      updateSetting(key, change.value as NamingSettingsModel[typeof key]);
    },
    [updateSetting]
  );

  const handleStandardNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'standardIssueFormat',
      season: true,
      issue: true,
      additional: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleDailyNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'dailyIssueFormat',
      season: true,
      issue: true,
      daily: true,
      additional: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleAnimeNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'animeIssueFormat',
      season: true,
      issue: true,
      anime: true,
      additional: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleNewspaperFolderNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'newspaperFolderFormat',
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleSeasonFolderNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'seasonFolderFormat',
      season: true,
      seasonTitle: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleSpecialsFolderNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'specialsFolderFormat',
      season: true,
      seasonTitle: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const renameIssues = hasSettings && settings.renameIssues.value;
  const replaceIllegalCharacters =
    hasSettings && settings.replaceIllegalCharacters.value;

  const multiIssueStyleOptions: EnhancedSelectInputValue<number>[] = [
    { key: 0, value: translate('Extend'), hint: 'S01E01-02-03' },
    { key: 1, value: translate('Duplicate'), hint: 'S01E01.S01E02' },
    { key: 2, value: translate('Repeat'), hint: 'S01E01E02E03' },
    { key: 3, value: translate('Scene'), hint: 'S01E01-E02-E03' },
    { key: 4, value: translate('Range'), hint: 'S01E01-03' },
    { key: 5, value: translate('PrefixedRange'), hint: 'S01E01-E03' },
  ];

  const colonReplacementOptions: EnhancedSelectInputValue<number>[] = [
    { key: 0, value: translate('Delete') },
    { key: 1, value: translate('ReplaceWithDash') },
    { key: 2, value: translate('ReplaceWithSpaceDash') },
    { key: 3, value: translate('ReplaceWithSpaceDashSpace') },
    {
      key: 4,
      value: translate('SmartReplace'),
      hint: translate('SmartReplaceHint'),
    },
    {
      key: 5,
      value: translate('Custom'),
      hint: translate('CustomColonReplacementFormatHint'),
    },
  ];

  const standardIssueFormatHelpTexts = [];
  const standardIssueFormatErrors = [];
  const dailyIssueFormatHelpTexts = [];
  const dailyIssueFormatErrors = [];
  const animeIssueFormatHelpTexts = [];
  const animeIssueFormatErrors = [];
  const newspaperFolderFormatHelpTexts = [];
  const newspaperFolderFormatErrors = [];
  const seasonFolderFormatHelpTexts = [];
  const seasonFolderFormatErrors = [];
  const specialsFolderFormatHelpTexts = [];
  const specialsFolderFormatErrors = [];

  if (examplesPopulated) {
    if (examples.singleIssueExample) {
      standardIssueFormatHelpTexts.push(
        `${translate('SingleIssue')}: ${examples.singleIssueExample}`
      );
    } else {
      standardIssueFormatErrors.push({
        message: translate('SingleIssueInvalidFormat'),
      });
    }

    if (examples.multiIssueExample) {
      standardIssueFormatHelpTexts.push(
        `${translate('MultiIssue')}: ${examples.multiIssueExample}`
      );
    } else {
      standardIssueFormatErrors.push({
        message: translate('MultiIssueInvalidFormat'),
      });
    }

    if (examples.dailyIssueExample) {
      dailyIssueFormatHelpTexts.push(
        `${translate('Example')}: ${examples.dailyIssueExample}`
      );
    } else {
      dailyIssueFormatErrors.push({ message: translate('InvalidFormat') });
    }

    if (examples.animeIssueExample) {
      animeIssueFormatHelpTexts.push(
        `${translate('SingleIssue')}: ${examples.animeIssueExample}`
      );
    } else {
      animeIssueFormatErrors.push({
        message: translate('SingleIssueInvalidFormat'),
      });
    }

    if (examples.animeMultiIssueExample) {
      animeIssueFormatHelpTexts.push(
        `${translate('MultiIssue')}: ${examples.animeMultiIssueExample}`
      );
    } else {
      animeIssueFormatErrors.push({
        message: translate('MultiIssueInvalidFormat'),
      });
    }

    if (examples.newspaperFolderExample) {
      newspaperFolderFormatHelpTexts.push(
        `${translate('Example')}: ${examples.newspaperFolderExample}`
      );
    } else {
      newspaperFolderFormatErrors.push({ message: translate('InvalidFormat') });
    }

    if (examples.seasonFolderExample) {
      seasonFolderFormatHelpTexts.push(
        `${translate('Example')}: ${examples.seasonFolderExample}`
      );
    } else {
      seasonFolderFormatErrors.push({ message: translate('InvalidFormat') });
    }

    if (examples.specialsFolderExample) {
      specialsFolderFormatHelpTexts.push(
        `${translate('Example')}: ${examples.specialsFolderExample}`
      );
    } else {
      specialsFolderFormatErrors.push({ message: translate('InvalidFormat') });
    }
  }

  useEffect(() => {
    onChildStateChange({
      hasPendingChanges,
      isSaving,
    });
  }, [hasPendingChanges, isSaving, onChildStateChange]);

  useEffect(() => {
    setChildSave(saveSettings);
  }, [setChildSave, saveSettings]);

  return (
    <FieldSet
      legend={translate('IssueNaming')}
      caption={translate('IssueNamingCaption')}
    >
      {isFetching ? <LoadingIndicator /> : null}
      {!isFetching && error ? (
        <Alert kind={kinds.DANGER}>
          {translate('NamingSettingsLoadError')}
        </Alert>
      ) : null}
      {hasSettings && !isFetching && !error ? (
        <Form>
          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('RenameIssues')}</FormLabel>
            <FormInputHelpText text={translate('RenameIssuesHelpText')} />
            <FormInput
              type={inputTypes.CHECK}
              name="renameIssues"
              onChange={handleInputChange}
              {...settings.renameIssues}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('ReplaceIllegalCharacters')}</FormLabel>
            <FormInputHelpText
              text={translate('ReplaceIllegalCharactersHelpText')}
            />
            <FormInput
              type={inputTypes.CHECK}
              name="replaceIllegalCharacters"
              onChange={handleInputChange}
              {...settings.replaceIllegalCharacters}
            />
          </FormRow>

          {replaceIllegalCharacters ? (
            <FormRow size={sizes.MEDIUM}>
              <FormLabel>{translate('ColonReplacement')}</FormLabel>
              <FormInputHelpText
                text={translate('ColonReplacementFormatHelpText')}
              />
              <FormInput
                type={inputTypes.SELECT}
                name="colonReplacementFormat"
                values={colonReplacementOptions}
                onChange={handleInputChange}
                {...settings.colonReplacementFormat}
              />
            </FormRow>
          ) : null}

          {replaceIllegalCharacters &&
          settings.colonReplacementFormat.value === 5 ? (
            <FormRow size={sizes.MEDIUM}>
              <FormLabel>{translate('CustomColonReplacement')}</FormLabel>
              <FormInputHelpText
                text={translate('CustomColonReplacementFormatHelpText')}
              />
              <FormInput
                type={inputTypes.TEXT}
                name="customColonReplacementFormat"
                onChange={handleInputChange}
                {...settings.customColonReplacementFormat}
              />
            </FormRow>
          ) : null}

          {renameIssues ? (
            <>
              <FormRow size={sizes.LARGE}>
                <FormLabel>{translate('StandardIssueFormat')}</FormLabel>

                {standardIssueFormatHelpTexts.map((text, index) => (
                  <FormInputHelpText key={index} text={text} />
                ))}

                <FormInput
                  inputClassName={styles.namingInput}
                  type={inputTypes.TEXT}
                  name="standardIssueFormat"
                  buttons={
                    <FormInputButton
                      onPress={handleStandardNamingModalOpenClick}
                    >
                      ?
                    </FormInputButton>
                  }
                  onChange={handleInputChange}
                  {...settings.standardIssueFormat}
                  errors={[
                    ...standardIssueFormatErrors,
                    ...settings.standardIssueFormat.errors,
                  ]}
                />
              </FormRow>

              <FormRow size={sizes.LARGE}>
                <FormLabel>{translate('DailyIssueFormat')}</FormLabel>

                {dailyIssueFormatHelpTexts.map((text, index) => (
                  <FormInputHelpText key={index} text={text} />
                ))}

                <FormInput
                  inputClassName={styles.namingInput}
                  type={inputTypes.TEXT}
                  name="dailyIssueFormat"
                  buttons={
                    <FormInputButton onPress={handleDailyNamingModalOpenClick}>
                      ?
                    </FormInputButton>
                  }
                  onChange={handleInputChange}
                  {...settings.dailyIssueFormat}
                  errors={[
                    ...dailyIssueFormatErrors,
                    ...settings.dailyIssueFormat.errors,
                  ]}
                />
              </FormRow>

              <FormRow size={sizes.LARGE}>
                <FormLabel>{translate('AnimeIssueFormat')}</FormLabel>

                {animeIssueFormatHelpTexts.map((text, index) => (
                  <FormInputHelpText key={index} text={text} />
                ))}

                <FormInput
                  inputClassName={styles.namingInput}
                  type={inputTypes.TEXT}
                  name="animeIssueFormat"
                  buttons={
                    <FormInputButton onPress={handleAnimeNamingModalOpenClick}>
                      ?
                    </FormInputButton>
                  }
                  onChange={handleInputChange}
                  {...settings.animeIssueFormat}
                  errors={[
                    ...animeIssueFormatErrors,
                    ...settings.animeIssueFormat.errors,
                  ]}
                />
              </FormRow>
            </>
          ) : null}

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('NewspaperFolderFormat')}</FormLabel>

            <FormInputHelpText text={translate('NewspaperFolderFormatHelpText')} />

            {newspaperFolderFormatHelpTexts.map((text, index) => (
              <FormInputHelpText key={index} text={text} />
            ))}

            <FormInput
              inputClassName={styles.namingInput}
              type={inputTypes.TEXT}
              name="newspaperFolderFormat"
              buttons={
                <FormInputButton
                  onPress={handleNewspaperFolderNamingModalOpenClick}
                >
                  ?
                </FormInputButton>
              }
              onChange={handleInputChange}
              {...settings.newspaperFolderFormat}
              errors={[
                ...newspaperFolderFormatErrors,
                ...settings.newspaperFolderFormat.errors,
              ]}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('SeasonFolderFormat')}</FormLabel>

            {seasonFolderFormatHelpTexts.map((text, index) => (
              <FormInputHelpText key={index} text={text} />
            ))}

            <FormInput
              inputClassName={styles.namingInput}
              type={inputTypes.TEXT}
              name="seasonFolderFormat"
              buttons={
                <FormInputButton
                  onPress={handleSeasonFolderNamingModalOpenClick}
                >
                  ?
                </FormInputButton>
              }
              onChange={handleInputChange}
              {...settings.seasonFolderFormat}
              errors={[
                ...seasonFolderFormatErrors,
                ...settings.seasonFolderFormat.errors,
              ]}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('SpecialsFolderFormat')}</FormLabel>

            {specialsFolderFormatHelpTexts.map((text, index) => (
              <FormInputHelpText key={index} text={text} />
            ))}

            <FormInput
              inputClassName={styles.namingInput}
              type={inputTypes.TEXT}
              name="specialsFolderFormat"
              buttons={
                <FormInputButton
                  onPress={handleSpecialsFolderNamingModalOpenClick}
                >
                  ?
                </FormInputButton>
              }
              onChange={handleInputChange}
              {...settings.specialsFolderFormat}
              errors={[
                ...specialsFolderFormatErrors,
                ...settings.specialsFolderFormat.errors,
              ]}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('MultiIssueStyle')}</FormLabel>

            <FormInput
              type={inputTypes.SELECT}
              name="multiIssueStyle"
              values={multiIssueStyleOptions}
              onChange={handleInputChange}
              {...settings.multiIssueStyle}
            />
          </FormRow>

          {namingModalOptions ? (
            <NamingModal
              isOpen={isNamingModalOpen}
              {...namingModalOptions}
              value={settings[namingModalOptions.name].value}
              onInputChange={handleInputChange}
              onModalClose={setNamingModalClosed}
            />
          ) : null}
        </Form>
      ) : null}
    </FieldSet>
  );
}

export default Naming;
