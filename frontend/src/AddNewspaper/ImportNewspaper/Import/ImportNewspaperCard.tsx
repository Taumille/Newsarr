import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import CheckInput from 'Components/Form/CheckInput';
import LanguageSelectInput from 'Components/Form/Select/LanguageSelectInput';
import MonitorIssuesSelectInput from 'Components/Form/Select/MonitorIssuesSelectInput';
import NewspaperTypeSelectInput from 'Components/Form/Select/NewspaperTypeSelectInput';
import QualityProfileSelectInput from 'Components/Form/Select/QualityProfileSelectInput';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import NewspaperPoster from 'Newspaper/NewspaperPoster';
import { CheckInputChanged, InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import { ImportNewspaperEligibility } from './importNewspaperEligibility';
import {
  ImportNewspaperItem,
  UnamppedFolderItem,
  updateImportNewspaperItem,
  useImportNewspaperItem,
} from './importNewspaperStore';
import ImportNewspaperSelectNewspaper from './SelectNewspaper/ImportNewspaperSelectNewspaper';
import styles from './ImportNewspaperCard.module.css';

const HIDE_HINT = { includeHint: false };

function getMatchStatusLabel(eligibility: ImportNewspaperEligibility) {
  switch (eligibility) {
    case 'existing':
      return translate('AlreadyInLibrary');
    case 'duplicate':
      return translate('DuplicateMatch');
    case 'unmatched':
      return translate('Pending');
    case 'ready':
    default:
      return null;
  }
}

interface ImportNewspaperCardProps {
  unmappedFolder: UnamppedFolderItem;
  duplicateIds: string[];
  eligibility: ImportNewspaperEligibility;
  isCompact: boolean;
  isStacked: boolean;
}

function ImportNewspaperCard({
  unmappedFolder,
  duplicateIds,
  eligibility,
  isCompact,
  isStacked,
}: ImportNewspaperCardProps) {
  const id = unmappedFolder.id;

  const item = useImportNewspaperItem(unmappedFolder.id);

  const {
    relativePath,
    language,
    monitor,
    qualityProfileId,
    newspaperType,
    selectedNewspaper,
  } = item ?? {};

  const { setItemStates, toggleSelected, useIsSelected } =
    useSelect<ImportNewspaperItem>();
  const isSelected = useIsSelected(id);
  const isBlocked = eligibility === 'unmatched' || eligibility === 'existing';
  const needsAttention =
    isBlocked || (eligibility === 'duplicate' && !isSelected);
  const matchStatusLabel = getMatchStatusLabel(eligibility);

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged) => {
      updateImportNewspaperItem({ id, [name]: value });
    },
    [id]
  );

  const handleSelectedChange = useCallback(
    ({ value, shiftKey }: CheckInputChanged) => {
      if (eligibility === 'duplicate') {
        setItemStates(
          value
            ? duplicateIds.map((duplicateId) => ({
                id: duplicateId,
                isSelected: duplicateId === id,
              }))
            : [{ id, isSelected: false }]
        );

        return;
      }

      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [id, duplicateIds, eligibility, setItemStates, toggleSelected]
  );

  const [isSearching, setIsSearching] = useState(false);

  return (
    <div
      className={classNames(
        styles.rowLayout,
        isCompact && styles.compact,
        isStacked && styles.stacked,
        needsAttention && styles.needsAttention,
        selectedNewspaper && styles.matched,
        isSearching && styles.searching
      )}
    >
      <CheckInput
        className={styles.selectInput}
        containerClassName={styles.selectContainer}
        name={id}
        ariaLabel={translate('SelectRow')}
        value={isSelected}
        isDisabled={isBlocked}
        onChange={handleSelectedChange}
      />

      <div className={styles.poster}>
        {selectedNewspaper ? (
          <NewspaperPoster
            title={selectedNewspaper.title}
            images={selectedNewspaper.images}
            size={250}
            lazy={false}
            overflow={true}
          />
        ) : (
          <div className={styles.posterPlaceholder}>?</div>
        )}
      </div>

      <div
        className={classNames(
          styles.newspaperInfo,
          needsAttention && styles.attentionInfo
        )}
      >
        <div className={styles.identity}>
          {selectedNewspaper ? (
            <>
              <div className={styles.titleRow}>
                <ImportNewspaperSelectNewspaper
                  id={id}
                  onInputChange={handleInputChange}
                  onEditingChange={setIsSearching}
                />
              </div>

              <div className={styles.source}>
                <span className={styles.folder}>{relativePath}</span>
                {selectedNewspaper.network
                  ? ` · ${selectedNewspaper.network}`
                  : null}
              </div>
            </>
          ) : (
            <>
              <div className={styles.folderName}>{relativePath}</div>
              <div className={styles.source}>
                <span className={styles.folder}>{unmappedFolder.path}</span>
              </div>
            </>
          )}
        </div>

        {needsAttention && matchStatusLabel ? (
          <>
            <Label
              className={classNames(
                styles.matchStatus,
                !selectedNewspaper && styles.matchStatusStackedHidden
              )}
              kind={kinds.WARNING}
            >
              {matchStatusLabel}
            </Label>

            {selectedNewspaper ? null : (
              <div className={styles.matchAction}>
                <ImportNewspaperSelectNewspaper
                  id={id}
                  onInputChange={handleInputChange}
                  onEditingChange={setIsSearching}
                />
              </div>
            )}
          </>
        ) : (
          <div className={styles.settingsRow}>
            <div className={styles.setting}>
              <div className={styles.settingLabel}>{translate('Monitor')}</div>

              <MonitorIssuesSelectInput
                name="monitor"
                value={monitor}
                modalTitle={translate('Monitor')}
                isDisabled={!selectedNewspaper}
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
                isDisabled={!selectedNewspaper}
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
                isDisabled={!selectedNewspaper}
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
                isDisabled={!selectedNewspaper}
                includeAny={false}
                onChange={handleInputChange}
              />
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

export default ImportNewspaperCard;
