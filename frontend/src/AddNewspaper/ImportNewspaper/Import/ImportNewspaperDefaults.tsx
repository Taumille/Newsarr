import React, { useCallback } from 'react';
import {
  AddNewspaperOptions,
  setAddNewspaperOption,
  useAddNewspaperLanguage,
  useAddNewspaperOptions,
} from 'AddNewspaper/addNewspaperOptionsStore';
import LanguageSelectInput from 'Components/Form/Select/LanguageSelectInput';
import MonitorIssuesSelectInput from 'Components/Form/Select/MonitorIssuesSelectInput';
import NewspaperTypeSelectInput from 'Components/Form/Select/NewspaperTypeSelectInput';
import QualityProfileSelectInput from 'Components/Form/Select/QualityProfileSelectInput';
import Button from 'Components/Link/Button';
import { kinds } from 'Helpers/Props';
import Language from 'Language/Language';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import styles from './ImportNewspaperDefaults.module.css';

const HIDE_HINT = { includeHint: false };

interface ImportNewspaperDefaultsProps {
  isApplyDisabled: boolean;
  onApplyDefaults: () => void;
}

function ImportNewspaperDefaults({
  isApplyDisabled,
  onApplyDefaults,
}: ImportNewspaperDefaultsProps) {
  const { monitor, qualityProfileId, newspaperType } = useAddNewspaperOptions();
  const language = useAddNewspaperLanguage();

  const handleInputChange = useCallback(
    ({
      name,
      value,
    }: InputChanged<string | number | boolean | number[] | Language>) => {
      setAddNewspaperOption(name as keyof AddNewspaperOptions, value);
    },
    []
  );

  return (
    <div className={styles.defaultsBar}>
      <div className={styles.defaultsContent}>
        <div className={styles.defaultsIdentity}>
          <div className={styles.defaultsTitle}>{translate('Defaults')}</div>
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>{translate('Monitor')}</div>
          <MonitorIssuesSelectInput
            name="monitor"
            value={monitor}
            modalTitle={translate('Monitor')}
            onChange={handleInputChange}
          />
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>
            {translate('QualityProfile')}
          </div>
          <QualityProfileSelectInput
            name="qualityProfileId"
            value={qualityProfileId}
            modalTitle={translate('QualityProfile')}
            onChange={handleInputChange}
          />
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>
            {translate('NewspaperType')}
          </div>
          <NewspaperTypeSelectInput
            name="newspaperType"
            value={newspaperType}
            modalTitle={translate('NewspaperType')}
            selectedValueOptions={HIDE_HINT}
            onChange={handleInputChange}
          />
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>
            {translate('MetadataLanguage')}
          </div>
          <LanguageSelectInput
            name="language"
            value={language}
            modalTitle={translate('MetadataLanguage')}
            includeAny={false}
            onChange={handleInputChange}
          />
        </div>

        <Button
          className={styles.applyButton}
          kind={kinds.DEFAULT}
          isDisabled={isApplyDisabled}
          onPress={onApplyDefaults}
        >
          {translate('ApplyToSelected')}
        </Button>
      </div>
    </div>
  );
}

export default ImportNewspaperDefaults;
