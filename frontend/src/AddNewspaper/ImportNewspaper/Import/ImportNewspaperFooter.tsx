import React, { useCallback, useMemo, useState } from 'react';
import {
  useAddNewspaperLanguage,
  useAddNewspaperOptions,
} from 'AddNewspaper/addNewspaperOptionsStore';
import { useSelect } from 'App/Select/SelectContext';
import CheckInput from 'Components/Form/CheckInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import PageContentFooter from 'Components/Page/PageContentFooter';
import Popover from 'Components/Tooltip/Popover';
import Tooltip from 'Components/Tooltip/Tooltip';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import useNewspaper from 'Newspaper/useNewspaper';
import MetadataSettingsModal from 'Settings/MetadataSource/MetadataSettingsModal';
import { CheckInputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import ImportNewspaperDefaults from './ImportNewspaperDefaults';
import {
  getImportNewspaperEligibility,
  getImportNewspaperSelection,
} from './importNewspaperEligibility';
import {
  ImportNewspaperItem,
  setImportNewspaperViewOption,
  startProcessing,
  stopProcessing,
  updateImportNewspaperItem,
  useHasSearchedItems,
  useImportNewspaperItems,
  useImportNewspaperViewOption,
  useLookupQueueHasItems,
} from './importNewspaperStore';
import { useImportNewspaper } from './useImportNewspaper';
import styles from './ImportNewspaperFooter.module.css';

function ImportNewspaperFooter() {
  const defaults = useAddNewspaperOptions();
  const defaultLanguage = useAddNewspaperLanguage();
  const items = useImportNewspaperItems();
  const compactRows = useImportNewspaperViewOption('compactRows');
  const isLookingUpNewspaper = useLookupQueueHasItems();
  const { data: existingNewspaper = [] } = useNewspaper();

  const existingTvdbIds = useMemo(() => {
    return new Set(existingNewspaper.map((newspaper) => newspaper.tvdbId));
  }, [existingNewspaper]);

  const { setItemStates, unselectAll, useSelectedIds } =
    useSelect<ImportNewspaperItem>();
  const selectedIds = useSelectedIds();

  const { importNewspaper, isImporting, importError } = useImportNewspaper();

  const eligibility = useMemo(
    () => getImportNewspaperEligibility(items, existingTvdbIds),
    [items, existingTvdbIds]
  );

  const { importableIds } = useMemo(
    () => getImportNewspaperSelection(eligibility, selectedIds),
    [eligibility, selectedIds]
  );

  const importableIdSet = useMemo(
    () => new Set(importableIds),
    [importableIds]
  );

  const selectableCount = useMemo(() => {
    let count = eligibility.duplicateIdsByTvdbId.size;

    eligibility.eligibilityById.forEach((status) => {
      if (status === 'ready') {
        count++;
      }
    });

    return count;
  }, [eligibility]);

  const {
    existingCount,
    hasUnsearchedItems,
    lookupCount,
    needsAttentionCount,
    readyCount,
  } = useMemo(() => {
    let unsearchedCount = 0;
    let readyCount = 0;
    let existingCount = 0;

    items.forEach((item) => {
      if (!item.hasSearched) {
        unsearchedCount++;
      }

      const status = eligibility.eligibilityById.get(item.id);

      if (status === 'existing') {
        existingCount++;
      } else if (
        status === 'ready' ||
        (status === 'duplicate' && importableIdSet.has(item.id))
      ) {
        readyCount++;
      }
    });

    return {
      existingCount,
      hasUnsearchedItems: !isLookingUpNewspaper && unsearchedCount > 0,
      lookupCount: unsearchedCount,
      needsAttentionCount: items.length - readyCount - existingCount,
      readyCount,
    };
  }, [items, isLookingUpNewspaper, eligibility, importableIdSet]);

  const selectAllValue = useMemo(() => {
    if (importableIds.length > 0 && importableIds.length === selectableCount) {
      return true;
    }

    if (importableIds.length === 0) {
      return false;
    }

    return null;
  }, [selectableCount, importableIds]);

  const handleSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        const selectedIdSet = new Set(selectedIds);
        const duplicateChoiceIds = new Set<string>();

        eligibility.duplicateIdsByTvdbId.forEach((ids) => {
          duplicateChoiceIds.add(
            ids.find((id) => selectedIdSet.has(id)) ?? ids[0]
          );
        });

        setItemStates(
          items.map((item) => {
            const status = eligibility.eligibilityById.get(item.id);

            return {
              id: item.id,
              isSelected: status === 'ready' || duplicateChoiceIds.has(item.id),
            };
          })
        );
      } else {
        unselectAll();
      }
    },
    [eligibility, items, selectedIds, setItemStates, unselectAll]
  );

  const handleCompactRowsChange = useCallback(
    ({ value }: CheckInputChanged) => {
      setImportNewspaperViewOption('compactRows', value);
    },
    []
  );

  const handleLookupPress = useCallback(() => {
    startProcessing();
  }, []);

  const handleCancelLookupPress = useCallback(() => {
    stopProcessing();
  }, []);

  const handleImportPress = useCallback(() => {
    importNewspaper(importableIds);
  }, [importNewspaper, importableIds]);

  const hasSearchedItems = useHasSearchedItems();
  const isMetadataSettingsDisabled = hasSearchedItems || isLookingUpNewspaper;
  const [isMetadataSettingsModalOpen, setIsMetadataSettingsModalOpen] =
    useState(false);

  const handleMetadataSettingsPress = useCallback(() => {
    setIsMetadataSettingsModalOpen(true);
  }, []);

  const handleMetadataSettingsModalClose = useCallback(() => {
    setIsMetadataSettingsModalOpen(false);
  }, []);

  const handleApplyDefaults = useCallback(() => {
    importableIds.forEach((id) => {
      updateImportNewspaperItem({
        id,
        language: defaultLanguage,
        monitor: defaults.monitor,
        qualityProfileId: defaults.qualityProfileId,
        seasonFolder: defaults.seasonFolder,
        newspaperType: defaults.newspaperType,
      });
    });
  }, [defaults, defaultLanguage, importableIds]);

  return (
    <PageContentFooter className={styles.footerShell}>
      <ImportNewspaperDefaults
        isApplyDisabled={!importableIds.length}
        onApplyDefaults={handleApplyDefaults}
      />

      <div className={styles.footerContent}>
        <div className={styles.footerRow}>
          <div className={styles.selectionGroup}>
            <CheckInput
              className={styles.selectAllInput}
              containerClassName={styles.selectAllContainer}
              name="selectAllRows"
              ariaLabel={translate('SelectAll')}
              value={selectAllValue}
              onChange={handleSelectAllChange}
            />

            <span className={styles.selectionLabel}>
              {translate('CountOfTotalSelected', {
                selectedCount: importableIds.length,
                totalCount: items.length,
              })}
            </span>
          </div>

          <div className={styles.queueStatus}>
            <span className={styles.statusItem}>
              <span className={styles.readyDot} />
              <strong>{translate('CountReady', { count: readyCount })}</strong>
            </span>

            {needsAttentionCount ? (
              <span className={styles.statusItem}>
                <span className={styles.attentionDot} />
                {translate('CountPending', { count: needsAttentionCount })}
              </span>
            ) : null}

            {existingCount ? (
              <span className={styles.statusItem}>
                <span className={styles.existingDot} />
                {translate('CountAlreadyInLibrary', { count: existingCount })}
              </span>
            ) : null}
          </div>

          <div className={styles.compactToggle}>
            <CheckInput
              className={styles.selectAllInput}
              containerClassName={styles.selectAllContainer}
              name="compactRows"
              ariaLabel={translate('CompactRows')}
              value={compactRows}
              onChange={handleCompactRowsChange}
            />

            <span className={styles.selectionLabel}>
              {translate('CompactRows')}
            </span>
          </div>

          <div className={styles.buttonGroup}>
            {isMetadataSettingsDisabled ? (
              <Tooltip
                anchor={
                  <Button kind={kinds.DEFAULT} isDisabled={true}>
                    {translate('MetadataSettings')}
                  </Button>
                }
                tooltip={translate('MetadataSettingsDisabledHelpText')}
                kind={kinds.INVERSE}
                position={tooltipPositions.TOP}
              />
            ) : (
              <Button
                kind={kinds.DEFAULT}
                onPress={handleMetadataSettingsPress}
              >
                {translate('MetadataSettings')}
              </Button>
            )}

            <div className={styles.importButtonContainer}>
              <SpinnerButton
                className={styles.importButton}
                kind={kinds.DEFAULT}
                isSpinning={isImporting}
                isDisabled={!importableIds.length || isLookingUpNewspaper}
                onPress={handleImportPress}
              >
                {translate('ImportCountNewspaper', {
                  selectedCount: importableIds.length,
                })}
              </SpinnerButton>

              {isLookingUpNewspaper ? (
                <Button
                  className={styles.stopButton}
                  kind={kinds.PRIMARY}
                  onPress={handleCancelLookupPress}
                >
                  <Icon name={icons.SPINNER} isSpinning={true} size={14} />

                  {translate('Stop')}
                </Button>
              ) : null}

              {hasUnsearchedItems ? (
                <Button
                  className={styles.loadingButton}
                  kind={kinds.PRIMARY}
                  onPress={handleLookupPress}
                >
                  {lookupCount === 1
                    ? translate('SearchCountFolder', { count: lookupCount })
                    : translate('SearchCountFolders', { count: lookupCount })}
                </Button>
              ) : null}

              {importError ? (
                <Popover
                  anchor={
                    <Icon
                      className={styles.importError}
                      name={icons.WARNING}
                      kind={kinds.WARNING}
                    />
                  }
                  title={translate('ImportErrors')}
                  body={
                    <ul>
                      {Array.isArray(importError.statusBody) ? (
                        importError.statusBody.map((error, index) => {
                          return <li key={index}>{error.errorMessage}</li>;
                        })
                      ) : (
                        <li>{JSON.stringify(importError.statusBody)}</li>
                      )}
                    </ul>
                  }
                  position={tooltipPositions.RIGHT}
                />
              ) : null}
            </div>
          </div>
        </div>
      </div>
      <MetadataSettingsModal
        isOpen={isMetadataSettingsModalOpen}
        onModalClose={handleMetadataSettingsModalClose}
      />
    </PageContentFooter>
  );
}

export default ImportNewspaperFooter;
