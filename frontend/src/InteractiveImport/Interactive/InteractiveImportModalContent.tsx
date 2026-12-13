import { cloneDeep, without } from 'lodash';
import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { create } from 'zustand';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import SelectInput, { SelectInputOption } from 'Components/Form/SelectInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import Menu from 'Components/Menu/Menu';
import MenuButton from 'Components/Menu/MenuButton';
import MenuContent from 'Components/Menu/MenuContent';
import SelectedMenuItem from 'Components/Menu/SelectedMenuItem';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Column from 'Components/Table/Column';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import { IssueFile } from 'IssueFile/IssueFile';
import {
  useDeleteIssueFiles,
  useUpdateIssueFiles,
} from 'IssueFile/useIssueFiles';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { align, icons, kinds, scrollDirections } from 'Helpers/Props';
import SelectIssueModal from 'InteractiveImport/Issue/SelectIssueModal';
import { SelectedIssue } from 'InteractiveImport/Issue/SelectIssueModalContent';
import ImportMode from 'InteractiveImport/ImportMode';
import SelectIndexerFlagsModal from 'InteractiveImport/IndexerFlags/SelectIndexerFlagsModal';
import InteractiveImport, {
  InteractiveImportCommandOptions,
} from 'InteractiveImport/InteractiveImport';
import {
  InteractiveImportOptionsStore,
  interactiveImportOptionsStore,
} from 'InteractiveImport/interactiveImportOptionsStore';
import SelectLanguageModal from 'InteractiveImport/Language/SelectLanguageModal';
import SelectQualityModal from 'InteractiveImport/Quality/SelectQualityModal';
import SelectReleaseGroupModal from 'InteractiveImport/ReleaseGroup/SelectReleaseGroupModal';
import ReleaseType from 'InteractiveImport/ReleaseType';
import SelectReleaseTypeModal from 'InteractiveImport/ReleaseType/SelectReleaseTypeModal';
import SelectSeasonModal from 'InteractiveImport/Season/SelectSeasonModal';
import SelectNewspaperModal from 'InteractiveImport/Newspaper/SelectNewspaperModal';
import useInteractiveImport, {
  useReprocessInteractiveImportItems,
  useUpdateInteractiveImportItem,
  useUpdateInteractiveImportItems,
} from 'InteractiveImport/useInteractiveImport';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import Newspaper from 'Newspaper/Newspaper';
import { SortCallback } from 'typings/callbacks';
import { CheckInputChanged } from 'typings/inputs';
import formatBytes from 'Utilities/Number/formatBytes';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import hasDifferentItems from 'Utilities/Object/hasDifferentItems';
import translate from 'Utilities/String/translate';
import InteractiveImportRow from './InteractiveImportRow';
import styles from './InteractiveImportModalContent.module.css';

type SelectType =
  | 'select'
  | 'newspaper'
  | 'season'
  | 'issue'
  | 'releaseGroup'
  | 'quality'
  | 'language'
  | 'indexerFlags'
  | 'releaseType';

// TODO: This feels janky to do, but not sure of a better way currently
type OnSelectedChangeCallback = React.ComponentProps<
  typeof InteractiveImportRow
>['onSelectedChange'];

const COLUMNS = [
  {
    name: 'relativePath',
    label: () => translate('RelativePath'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'newspaper',
    label: () => translate('NewspaperSingular'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'season',
    label: () => translate('Season'),
    isVisible: true,
  },
  {
    name: 'issues',
    label: () => translate('Issues'),
    isVisible: true,
  },
  {
    name: 'releaseGroup',
    label: () => translate('ReleaseGroup'),
    isVisible: true,
  },
  {
    name: 'quality',
    label: () => translate('Quality'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'languages',
    label: () => translate('Languages'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'size',
    label: () => translate('Size'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'releaseType',
    label: () => translate('ReleaseType'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'customFormats',
    label: React.createElement(Icon, {
      name: icons.INTERACTIVE,
      title: () => translate('CustomFormatScore'),
    }),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'indexerFlags',
    label: React.createElement(Icon, {
      name: icons.FLAG,
      title: () => translate('IndexerFlags'),
    }),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'rejections',
    label: React.createElement(Icon, {
      name: icons.DANGER,
      kind: kinds.DANGER,
      title: () => translate('Rejections'),
    }),
    isSortable: true,
    isVisible: true,
  },
];

const importModeOptions: SelectInputOption[] = [
  {
    key: 'chooseImportMode',
    value: () => translate('ChooseImportMode'),
    disabled: true,
  },
  {
    key: 'move',
    value: () => translate('MoveFiles'),
  },
  {
    key: 'copy',
    value: () => translate('HardlinkCopyFiles'),
  },
];

function isSameIssueFile(
  file: InteractiveImport,
  originalFile?: InteractiveImport
) {
  const { newspaper, seasonNumber, issues } = file;

  if (!originalFile) {
    return false;
  }

  if (!originalFile.newspaper || newspaper?.id !== originalFile.newspaper.id) {
    return false;
  }

  if (seasonNumber !== originalFile.seasonNumber) {
    return false;
  }

  return !hasDifferentItems(originalFile.issues, issues);
}

const filterExistingFilesStore = create<boolean>(() => false);

export interface InteractiveImportModalContentProps {
  downloadIds?: string[];
  newspaperId?: number;
  seasonNumber?: number;
  showNewspaper?: boolean;
  allowNewspaperChange?: boolean;
  showDelete?: boolean;
  showImportMode?: boolean;
  showFilterExistingFiles?: boolean;
  title?: string;
  folder?: string;
  sortKey?: string;
  sortDirection?: string;
  optionsStore?: InteractiveImportOptionsStore;
  modalTitle: string;
  onModalClose(): void;
}

function InteractiveImportModalContentInner(
  props: InteractiveImportModalContentProps
) {
  const {
    downloadIds,
    newspaperId,
    seasonNumber,
    allowNewspaperChange = true,
    showNewspaper = true,
    showFilterExistingFiles = false,
    showDelete = false,
    showImportMode = true,
    title,
    folder,
    optionsStore = interactiveImportOptionsStore,
    modalTitle,
    onModalClose,
  } = props;

  const filterExistingFiles = filterExistingFilesStore((state) => state);
  const [reprocessingItems, setReprocessingItems] = useState<Set<number>>(
    new Set()
  );

  const {
    isFetching,
    isFetched: isPopulated,
    error,
    data,
    originalItems,
  } = useInteractiveImport(
    {
      downloadIds,
      newspaperId,
      seasonNumber,
      folder,
      filterExistingFiles,
    },
    optionsStore
  );

  const { sortKey, sortDirection, importMode } = optionsStore.useOptions();

  const { updateInteractiveImportItem } = useUpdateInteractiveImportItem();
  const { updateInteractiveImportItems } = useUpdateInteractiveImportItems();

  const { reprocessInteractiveImportItems, isReprocessing } =
    useReprocessInteractiveImportItems();

  const wasReprocessing = usePrevious(isReprocessing);

  const items = data;

  const { isDeleting, deleteIssueFiles, deleteError } =
    useDeleteIssueFiles();

  const { updateIssueFiles } = useUpdateIssueFiles();

  const [invalidRowsSelected, setInvalidRowsSelected] = useState<number[]>([]);
  const [
    withoutIssueFileIdRowsSelected,
    setWithoutIssueFileIdRowsSelected,
  ] = useState<number[]>([]);
  const [selectModalOpen, setSelectModalOpen] = useState<SelectType | null>(
    null
  );
  const [isConfirmDeleteModalOpen, setIsConfirmDeleteModalOpen] =
    useState(false);
  const [interactiveImportErrorMessage, setInteractiveImportErrorMessage] =
    useState<string | null>(null);
  const previousIsDeleting = usePrevious(isDeleting);
  const executeCommand = useExecuteCommand();

  const {
    allSelected,
    allUnselected,
    selectAll,
    unselectAll,
    toggleSelected,
    useSelectedIds,
  } = useSelect<InteractiveImport>();

  const columns: Column[] = useMemo(() => {
    const result: Column[] = cloneDeep(COLUMNS);

    if (!showNewspaper) {
      const newspaperColumn = result.find((c) => c.name === 'newspaper');

      if (newspaperColumn) {
        newspaperColumn.isVisible = false;
      }
    }

    const showIndexerFlags = items.some((item) => item.indexerFlags);

    if (!showIndexerFlags) {
      const indexerFlagsColumn = result.find((c) => c.name === 'indexerFlags');

      if (indexerFlagsColumn) {
        indexerFlagsColumn.isVisible = false;
      }
    }

    return result;
  }, [showNewspaper, items]);

  const selectedIds = useSelectedIds();

  const bulkSelectOptions = useMemo(() => {
    const { seasonSelectDisabled, issueSelectDisabled } = items.reduce(
      (acc, item) => {
        if (!selectedIds.includes(item.id)) {
          return acc;
        }

        const lastSelectedSeason = acc.lastSelectedSeason;

        acc.seasonSelectDisabled ||= !item.newspaper;
        acc.issueSelectDisabled ||=
          item.seasonNumber === undefined ||
          (lastSelectedSeason >= 0 && item.seasonNumber !== lastSelectedSeason);
        acc.lastSelectedSeason = item.seasonNumber ?? -1;

        return acc;
      },
      {
        seasonSelectDisabled: false,
        issueSelectDisabled: false,
        lastSelectedSeason: -1,
      }
    );

    const options: SelectInputOption[] = [
      {
        key: 'select',
        value: translate('SelectDropdown'),
        disabled: true,
      },
      {
        key: 'season',
        value: translate('SelectSeason'),
        disabled: seasonSelectDisabled,
      },
      {
        key: 'issue',
        value: translate('SelectIssues'),
        disabled: issueSelectDisabled,
      },
      {
        key: 'quality',
        value: translate('SelectQuality'),
      },
      {
        key: 'releaseGroup',
        value: translate('SelectReleaseGroup'),
      },
      {
        key: 'language',
        value: translate('SelectLanguage'),
      },
      {
        key: 'indexerFlags',
        value: translate('SelectIndexerFlags'),
      },
      {
        key: 'releaseType',
        value: translate('SelectReleaseType'),
      },
    ];

    if (allowNewspaperChange) {
      options.splice(1, 0, {
        key: 'newspaper',
        value: translate('SelectNewspaper'),
      });
    }

    return options;
  }, [allowNewspaperChange, items, selectedIds]);

  const { totalDeleteIssueFileCount, totalDeleteIssueFileSize } =
    useMemo(() => {
      return items.reduce(
        (acc, item) => {
          if (selectedIds.indexOf(item.id) > -1 && item.issueFileId) {
            acc.totalDeleteIssueFileCount++;
            acc.totalDeleteIssueFileSize += item.size;
          }

          return acc;
        },
        {
          totalDeleteIssueFileCount: 0,
          totalDeleteIssueFileSize: 0,
        }
      );
    }, [items, selectedIds]);

  useEffect(() => {
    if (!isDeleting && previousIsDeleting && !deleteError) {
      onModalClose();
    }
  }, [previousIsDeleting, isDeleting, deleteError, onModalClose]);

  const handleSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        selectAll();
      } else {
        unselectAll();
      }
    },
    [selectAll, unselectAll]
  );

  const handleSelectedChange = useCallback<OnSelectedChangeCallback>(
    ({ id, value, hasIssueFileId, shiftKey = false }) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });

      setWithoutIssueFileIdRowsSelected(
        hasIssueFileId || !value
          ? without(withoutIssueFileIdRowsSelected, id as number)
          : [...withoutIssueFileIdRowsSelected, id as number]
      );
    },
    [
      withoutIssueFileIdRowsSelected,
      setWithoutIssueFileIdRowsSelected,
      toggleSelected,
    ]
  );

  const handleValidRowChange = useCallback(
    (id: number, isValid: boolean) => {
      if (isValid && invalidRowsSelected.includes(id)) {
        setInvalidRowsSelected(without(invalidRowsSelected, id));
      } else if (!isValid && !invalidRowsSelected.includes(id)) {
        setInvalidRowsSelected([...invalidRowsSelected, id]);
      }
    },
    [invalidRowsSelected, setInvalidRowsSelected]
  );

  const handleDeleteSelectedPress = useCallback(() => {
    setIsConfirmDeleteModalOpen(true);
  }, [setIsConfirmDeleteModalOpen]);

  const handleConfirmDelete = useCallback(() => {
    setIsConfirmDeleteModalOpen(false);

    const issueFileIds = items.reduce((acc: number[], item) => {
      if (selectedIds.indexOf(item.id) > -1 && item.issueFileId) {
        acc.push(item.issueFileId);
      }

      return acc;
    }, []);

    deleteIssueFiles({ issueFileIds });
  }, [items, selectedIds, setIsConfirmDeleteModalOpen, deleteIssueFiles]);

  const handleConfirmDeleteModalClose = useCallback(() => {
    setIsConfirmDeleteModalOpen(false);
  }, [setIsConfirmDeleteModalOpen]);

  const handleImportSelectedPress = useCallback(() => {
    const finalImportMode =
      downloadIds || !showImportMode ? 'auto' : importMode;

    const existingFiles: Partial<IssueFile>[] = [];
    const files: InteractiveImportCommandOptions[] = [];

    if (finalImportMode === 'chooseImportMode') {
      setInteractiveImportErrorMessage(
        translate('InteractiveImportNoImportMode')
      );

      return;
    }

    const seenIssueIds = new Set<number>();
    let hasDuplicateIssues = false;

    items.forEach((item) => {
      const isSelected = selectedIds.indexOf(item.id) > -1;

      if (isSelected) {
        const {
          downloadId,
          newspaper,
          seasonNumber,
          issues,
          releaseGroup,
          quality,
          languages,
          indexerFlags,
          issueFileId,
          releaseType,
        } = item;

        if (!newspaper) {
          setInteractiveImportErrorMessage(
            translate('InteractiveImportNoNewspaper')
          );
          return;
        }

        if (isNaN(seasonNumber)) {
          setInteractiveImportErrorMessage(
            translate('InteractiveImportNoSeason')
          );
          return;
        }

        if (!issues || !issues.length) {
          setInteractiveImportErrorMessage(
            translate('InteractiveImportNoIssue')
          );
          return;
        }

        if (!quality) {
          setInteractiveImportErrorMessage(
            translate('InteractiveImportNoQuality')
          );
          return;
        }

        if (!languages) {
          setInteractiveImportErrorMessage(
            translate('InteractiveImportNoLanguage')
          );
          return;
        }

        if (!hasDuplicateIssues) {
          for (const issue of issues) {
            const hasAlreadySeen = seenIssueIds.has(issue.id);

            seenIssueIds.add(issue.id);

            if (hasAlreadySeen) {
              hasDuplicateIssues = true;
              return;
            }
          }
        }

        setInteractiveImportErrorMessage(null);

        if (issueFileId) {
          const originalItem = originalItems.find((i) => i.id === item.id);

          if (isSameIssueFile(item, originalItem)) {
            existingFiles.push({
              id: issueFileId,
              releaseGroup,
              quality,
              languages,
              indexerFlags,
              releaseType,
            });

            return;
          }
        }

        files.push({
          path: item.path,
          folderName: item.folderName,
          newspaperId: newspaper.id,
          issueIds: issues.map((e) => e.id),
          releaseGroup,
          quality,
          languages,
          indexerFlags,
          releaseType,
          downloadId,
          issueFileId,
        });
      }
    });

    if (hasDuplicateIssues) {
      setInteractiveImportErrorMessage(
        translate('InteractiveImportDuplicateIssues')
      );

      return;
    }

    let shouldClose = false;

    if (existingFiles.length) {
      updateIssueFiles(existingFiles);

      shouldClose = true;
    }

    if (files.length) {
      executeCommand({
        name: CommandNames.ManualImport,
        files,
        importMode: finalImportMode,
        priority: 'high',
      });

      shouldClose = true;
    }

    if (shouldClose) {
      onModalClose();
    }
  }, [
    downloadIds,
    showImportMode,
    importMode,
    items,
    originalItems,
    selectedIds,
    onModalClose,
    executeCommand,
    updateIssueFiles,
  ]);

  const handleSetInteractiveImportMode = useCallback(
    ({ importMode }: { importMode: ImportMode }) => {
      optionsStore.setOption('importMode', importMode);
    },
    [optionsStore]
  );

  const handleSortPress = useCallback<SortCallback>(
    (sortKey, sortDirection) => {
      optionsStore.setSort({ sortKey, sortDirection });
    },
    [optionsStore]
  );

  const handleFilterExistingFilesChange = useCallback(
    (value: string | undefined) => {
      const filter = value !== 'all';
      filterExistingFilesStore.setState(filter);
    },
    []
  );

  const handleImportModeChange = useCallback<
    ({ value }: { value: string }) => void
  >(
    ({ value }) => {
      handleSetInteractiveImportMode({ importMode: value as ImportMode });
    },
    [handleSetInteractiveImportMode]
  );

  const handleSelectModalSelect = useCallback<
    ({ value }: { value: string }) => void
  >(
    ({ value }) => {
      setSelectModalOpen(value as SelectType);
    },
    [setSelectModalOpen]
  );

  const handleSelectModalClose = useCallback(() => {
    setSelectModalOpen(null);
  }, [setSelectModalOpen]);

  const handleReprocessItems = useCallback(
    (ids: number[]) => {
      setReprocessingItems((prev) => {
        const newSet = new Set(prev);

        ids.forEach((id) => newSet.add(id));

        return newSet;
      });

      reprocessInteractiveImportItems(ids);
    },
    [reprocessInteractiveImportItems]
  );

  const handleNewspaperSelect = useCallback(
    (newspaper: Newspaper) => {
      const updates = {
        newspaper,
        seasonNumber: undefined,
        issues: [],
      };

      updateInteractiveImportItems(selectedIds, updates);

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleSeasonSelect = useCallback(
    (seasonNumber: number) => {
      const updates = {
        seasonNumber,
        issues: [],
      };

      updateInteractiveImportItems(selectedIds, updates);
      handleReprocessItems(selectedIds);

      setSelectModalOpen(null);
    },
    [
      selectedIds,
      setSelectModalOpen,
      updateInteractiveImportItems,
      handleReprocessItems,
    ]
  );

  const handleIssuesSelect = useCallback(
    (selectedIssues: SelectedIssue[]) => {
      selectedIssues.forEach(({ id, issues }) => {
        updateInteractiveImportItem(id, { issues });
      });

      const selectedIds = selectedIssues.map(({ id }) => id);
      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [updateInteractiveImportItem, setSelectModalOpen, handleReprocessItems]
  );

  const handleReleaseGroupSelect = useCallback(
    (releaseGroup: string) => {
      updateInteractiveImportItems(selectedIds, { releaseGroup });

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleLanguagesSelect = useCallback(
    (newLanguages: Language[]) => {
      updateInteractiveImportItems(selectedIds, { languages: newLanguages });

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleQualitySelect = useCallback(
    (quality: QualityModel) => {
      updateInteractiveImportItems(selectedIds, { quality });

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleIndexerFlagsSelect = useCallback(
    (indexerFlags: number) => {
      updateInteractiveImportItems(selectedIds, { indexerFlags });

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleReleaseTypeSelect = useCallback(
    (releaseType: string) => {
      updateInteractiveImportItems(selectedIds, {
        releaseType: releaseType as ReleaseType,
      });

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const orderedSelectedIds = items.reduce((acc: number[], file) => {
    if (selectedIds.includes(file.id)) {
      acc.push(file.id);
    }

    return acc;
  }, []);

  const selectedItem = selectedIds.length
    ? items.find((file) => file.id === selectedIds[0])
    : null;

  const errorMessage = getErrorMessage(
    error,
    translate('InteractiveImportLoadError')
  );

  useEffect(() => {
    if (!isReprocessing && wasReprocessing) {
      setReprocessingItems(new Set());
    }
  }, [isReprocessing, wasReprocessing]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {modalTitle} - {title || folder}
      </ModalHeader>

      <ModalBody scrollDirection={scrollDirections.BOTH}>
        {showFilterExistingFiles ? (
          <div className={styles.filterContainer}>
            <Menu alignMenu={align.RIGHT}>
              <MenuButton>
                <Icon name={icons.FILTER} size={22} />

                <div className={styles.filterText}>
                  {filterExistingFiles
                    ? translate('UnmappedFilesOnly')
                    : translate('AllFiles')}
                </div>
              </MenuButton>

              <MenuContent>
                <SelectedMenuItem
                  name="all"
                  isSelected={!filterExistingFiles}
                  onPress={handleFilterExistingFilesChange}
                >
                  {translate('AllFiles')}
                </SelectedMenuItem>

                <SelectedMenuItem
                  name="new"
                  isSelected={filterExistingFiles}
                  onPress={handleFilterExistingFilesChange}
                >
                  {translate('UnmappedFilesOnly')}
                </SelectedMenuItem>
              </MenuContent>
            </Menu>
          </div>
        ) : null}

        {isFetching ? <LoadingIndicator /> : null}

        {error ? <div>{errorMessage}</div> : null}

        {isPopulated && !!items.length && !isFetching && !isFetching ? (
          <Table
            columns={columns}
            horizontalScroll={true}
            selectAll={true}
            allSelected={allSelected}
            allUnselected={allUnselected}
            sortKey={sortKey}
            sortDirection={sortDirection}
            onSortPress={handleSortPress}
            onSelectAllChange={handleSelectAllChange}
          >
            <TableBody>
              {items.map((item) => {
                return (
                  <InteractiveImportRow
                    key={item.id}
                    {...item}
                    allowNewspaperChange={allowNewspaperChange}
                    columns={columns}
                    modalTitle={modalTitle}
                    isReprocessing={reprocessingItems.has(item.id)}
                    onReprocessItems={handleReprocessItems}
                    onSelectedChange={handleSelectedChange}
                    onValidRowChange={handleValidRowChange}
                  />
                );
              })}
            </TableBody>
          </Table>
        ) : null}

        {isPopulated && !items.length && !isFetching
          ? translate('InteractiveImportNoFilesFound')
          : null}
      </ModalBody>

      <ModalFooter className={styles.footer}>
        <div className={styles.leftButtons}>
          {showDelete ? (
            <SpinnerButton
              className={styles.deleteButton}
              kind={kinds.DANGER}
              isSpinning={isDeleting}
              isDisabled={
                !selectedIds.length || !!withoutIssueFileIdRowsSelected.length
              }
              onPress={handleDeleteSelectedPress}
            >
              {translate('Delete')}
            </SpinnerButton>
          ) : null}

          {!downloadIds && showImportMode ? (
            <SelectInput
              className={styles.importMode}
              name="importMode"
              value={importMode}
              values={importModeOptions}
              onChange={handleImportModeChange}
            />
          ) : null}

          <SelectInput
            className={styles.bulkSelect}
            name="select"
            value="select"
            values={bulkSelectOptions}
            isDisabled={!selectedIds.length}
            onChange={handleSelectModalSelect}
          />
        </div>

        <div className={styles.rightButtons}>
          {interactiveImportErrorMessage ? (
            <span className={styles.errorMessage}>
              {interactiveImportErrorMessage}
            </span>
          ) : null}

          <Button onPress={onModalClose}>Cancel</Button>

          <Button
            kind={kinds.SUCCESS}
            isDisabled={!selectedIds.length || !!invalidRowsSelected.length}
            onPress={handleImportSelectedPress}
          >
            {folder ? translate('Apply') : translate('Import')}
          </Button>
        </div>
      </ModalFooter>

      <SelectNewspaperModal
        isOpen={selectModalOpen === 'newspaper'}
        modalTitle={modalTitle}
        onNewspaperSelect={handleNewspaperSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectSeasonModal
        isOpen={selectModalOpen === 'season'}
        newspaperId={selectedItem?.newspaper?.id}
        modalTitle={modalTitle}
        onSeasonSelect={handleSeasonSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectIssueModal
        isOpen={selectModalOpen === 'issue'}
        selectedIds={orderedSelectedIds}
        newspaperId={selectedItem?.newspaper?.id}
        seasonNumbers={
          selectedItem?.seasonNumber == null
            ? undefined
            : [selectedItem.seasonNumber]
        }
        isAnime={selectedItem?.newspaper?.newspaperType === 'anime'}
        modalTitle={modalTitle}
        onIssuesSelect={handleIssuesSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectReleaseGroupModal
        isOpen={selectModalOpen === 'releaseGroup'}
        releaseGroup=""
        modalTitle={modalTitle}
        onReleaseGroupSelect={handleReleaseGroupSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectLanguageModal
        isOpen={selectModalOpen === 'language'}
        languageIds={[0]}
        modalTitle={modalTitle}
        onLanguagesSelect={handleLanguagesSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectQualityModal
        isOpen={selectModalOpen === 'quality'}
        qualityId={0}
        proper={false}
        real={false}
        modalTitle={modalTitle}
        onQualitySelect={handleQualitySelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectIndexerFlagsModal
        isOpen={selectModalOpen === 'indexerFlags'}
        indexerFlags={0}
        modalTitle={modalTitle}
        onIndexerFlagsSelect={handleIndexerFlagsSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectReleaseTypeModal
        isOpen={selectModalOpen === 'releaseType'}
        releaseType="unknown"
        modalTitle={modalTitle}
        onReleaseTypeSelect={handleReleaseTypeSelect}
        onModalClose={handleSelectModalClose}
      />

      <ConfirmModal
        isOpen={isConfirmDeleteModalOpen}
        kind={kinds.DANGER}
        title={translate('DeleteSelectedIssueFiles')}
        message={
          <>
            <div>{translate('DeleteSelectedIssueFilesHelpText')}</div>

            <div className={styles.deleteFilesMessage}>
              {translate('DeleteSelectedIssueFilesCount', {
                issueFileCount: totalDeleteIssueFileCount,
                size: formatBytes(totalDeleteIssueFileSize),
              })}
            </div>
          </>
        }
        confirmLabel={translate('Delete')}
        onConfirm={handleConfirmDelete}
        onCancel={handleConfirmDeleteModalClose}
      />
    </ModalContent>
  );
}

function InteractiveImportModalContent(
  props: InteractiveImportModalContentProps
) {
  const filterExistingFiles = filterExistingFilesStore((state) => state);

  const {
    downloadIds,
    newspaperId,
    seasonNumber,
    folder,
    optionsStore = interactiveImportOptionsStore,
  } = props;

  const { data } = useInteractiveImport(
    {
      downloadIds,
      newspaperId,
      seasonNumber,
      folder,
      filterExistingFiles,
    },
    optionsStore
  );

  return (
    <SelectProvider<InteractiveImport> items={data}>
      <InteractiveImportModalContentInner {...props} />
    </SelectProvider>
  );
}

export default InteractiveImportModalContent;
