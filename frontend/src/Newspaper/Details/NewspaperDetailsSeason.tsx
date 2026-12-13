import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useAppDimension } from 'App/appStore';
import CommandNames from 'Commands/CommandNames';
import { useCommands, useExecuteCommand } from 'Commands/useCommands';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import Menu from 'Components/Menu/Menu';
import MenuButton from 'Components/Menu/MenuButton';
import MenuContent from 'Components/Menu/MenuContent';
import MenuItem from 'Components/Menu/MenuItem';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import SpinnerIcon from 'Components/SpinnerIcon';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import Popover from 'Components/Tooltip/Popover';
import Issue from 'Issue/Issue';
import {
  setIssueOptions,
  setIssueSort,
  useIssueOptions,
} from 'Issue/issueOptionsStore';
import { getQueryKey, useToggleIssuesMonitored } from 'Issue/useIssue';
import { useSeasonIssues } from 'Issue/useIssues';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { align, icons, tooltipPositions } from 'Helpers/Props';
import { SortDirection } from 'Helpers/Props/sortDirections';
import InteractiveImportModal from 'InteractiveImport/InteractiveImportModal';
import { manageIssuesOptionsStore } from 'InteractiveImport/interactiveImportOptionsStore';
import OrganizePreviewModal from 'Organize/OrganizePreviewModal';
import NewspaperHistoryModal from 'Newspaper/History/NewspaperHistoryModal';
import SeasonInteractiveSearchModal from 'Newspaper/Search/SeasonInteractiveSearchModal';
import { Statistics } from 'Newspaper/Newspaper';
import { useSingleNewspaper, useToggleSeasonMonitored } from 'Newspaper/useNewspaper';
import { TableOptionsChangePayload } from 'typings/Table';
import { findCommand, isCommandExecuting } from 'Utilities/Command';
import isAfter from 'Utilities/Date/isAfter';
import isBefore from 'Utilities/Date/isBefore';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import getToggledRange from 'Utilities/Table/getToggledRange';
import IssueRow from './IssueRow';
import SeasonInfo from './SeasonInfo';
import SeasonProgressLabel from './SeasonProgressLabel';
import styles from './NewspaperDetailsSeason.module.css';

function getSeasonStatistics(issues: Issue[]) {
  let issueCount = 0;
  let issueFileCount = 0;
  let totalIssueCount = 0;
  let monitoredIssueCount = 0;
  let hasMonitoredIssues = false;
  const sizeOnDisk = 0;

  issues.forEach((issue) => {
    if (
      issue.issueFileId ||
      (issue.monitored && isBefore(issue.airDateUtc))
    ) {
      issueCount++;
    }

    if (issue.issueFileId) {
      issueFileCount++;
    }

    if (issue.monitored) {
      monitoredIssueCount++;
      hasMonitoredIssues = true;
    }

    totalIssueCount++;
  });

  return {
    issueCount,
    issueFileCount,
    totalIssueCount,
    monitoredIssueCount,
    hasMonitoredIssues,
    sizeOnDisk,
  };
}

function useIsSearching(newspaperId: number, seasonNumber: number) {
  const { data: commands } = useCommands();
  return isCommandExecuting(
    findCommand(commands, {
      name: CommandNames.SeasonSearch,
      newspaperId,
      seasonNumber,
    })
  );
}

interface NewspaperDetailsSeasonProps {
  newspaperId: number;
  monitored: boolean;
  seasonNumber: number;
  statistics?: Statistics;
  title?: string;
  isExpanded?: boolean;
  onExpandPress: (seasonNumber: number, isExpanded: boolean) => void;
}

function NewspaperDetailsSeason({
  newspaperId,
  monitored,
  seasonNumber,
  statistics = {} as Statistics,
  title,
  isExpanded,
  onExpandPress,
}: NewspaperDetailsSeasonProps) {
  const executeCommand = useExecuteCommand();
  const { monitored: newspaperMonitored, path } = useSingleNewspaper(newspaperId)!;
  const { data: items } = useSeasonIssues(newspaperId, seasonNumber);

  const { columns, sortKey, sortDirection } = useIssueOptions();

  const isSmallScreen = useAppDimension('isSmallScreen');
  const isSearching = useIsSearching(newspaperId, seasonNumber);

  const { sizeOnDisk = 0 } = statistics;

  const {
    issueCount,
    issueFileCount,
    totalIssueCount,
    monitoredIssueCount,
    hasMonitoredIssues,
  } = getSeasonStatistics(items);

  const previousIssueFileCount = usePrevious(issueFileCount);

  const [isOrganizeModalOpen, setIsOrganizeModalOpen] = useState(false);
  const [isManageIssuesOpen, setIsManageIssuesOpen] = useState(false);
  const [isHistoryModalOpen, setIsHistoryModalOpen] = useState(false);
  const [isInteractiveSearchModalOpen, setIsInteractiveSearchModalOpen] =
    useState(false);

  const { toggleIssuesMonitored, isToggling, togglingIssueIds } =
    useToggleIssuesMonitored(getQueryKey('issues')!);

  const { toggleSeasonMonitored, isTogglingSeasonMonitored } =
    useToggleSeasonMonitored(newspaperId);

  const lastToggledIssue = useRef<number | null>(null);
  const hasSetInitalExpand = useRef(false);

  const seasonNumberTitle =
    seasonNumber === 0
      ? translate('Specials')
      : translate('SeasonNumberToken', { seasonNumber });
  const seasonActionsLabel = translate('SeasonActions', {
    season: seasonNumberTitle,
  });
  const showIssuesLabel = translate('ShowIssuesForSeason', {
    season: seasonNumberTitle,
  });
  const hideIssuesLabel = translate('HideIssuesForSeason', {
    season: seasonNumberTitle,
  });
  const monitorSeasonLabel = translate(
    monitored ? 'StopMonitoringSeason' : 'MonitorSeason',
    { season: seasonNumberTitle }
  );
  const searchSeasonLabel = translate('SearchForMonitoredIssuesInSeason', {
    season: seasonNumberTitle,
  });
  const noMonitoredIssuesLabel = translate('NoMonitoredIssuesInSeason', {
    season: seasonNumberTitle,
  });
  const interactiveSearchLabel = translate('InteractiveSearchForSeason', {
    season: seasonNumberTitle,
  });
  const previewRenameLabel = translate('PreviewRenameForSeason', {
    season: seasonNumberTitle,
  });
  const manageIssuesLabel = translate('ManageIssueFilesForSeason', {
    season: seasonNumberTitle,
  });
  const historyLabel = translate('ViewHistoryForSeason', {
    season: seasonNumberTitle,
  });

  const handleMonitorSeasonPress = useCallback(
    (value: boolean) => {
      toggleSeasonMonitored({
        seasonNumber,
        monitored: value,
      });
    },
    [seasonNumber, toggleSeasonMonitored]
  );

  const handleExpandPress = useCallback(() => {
    onExpandPress(seasonNumber, !isExpanded);
  }, [seasonNumber, isExpanded, onExpandPress]);

  const handleMonitorIssuePress = useCallback(
    (
      issueId: number,
      value: boolean,
      { shiftKey }: { shiftKey: boolean }
    ) => {
      const lastToggled = lastToggledIssue.current;
      const issueIds = new Set([issueId]);

      if (shiftKey && lastToggled) {
        const { lower, upper } = getToggledRange(items, issueId, lastToggled);

        for (let i = lower; i < upper; i++) {
          issueIds.add(items[i].id);
        }
      }

      lastToggledIssue.current = issueId;

      toggleIssuesMonitored({
        issueIds: Array.from(issueIds),
        monitored: value,
      });
    },
    [items, toggleIssuesMonitored]
  );

  const handleSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.SeasonSearch,
      newspaperId,
      seasonNumber,
    });
  }, [newspaperId, seasonNumber, executeCommand]);

  const handleOrganizePress = useCallback(() => {
    setIsOrganizeModalOpen(true);
  }, []);

  const handleOrganizeModalClose = useCallback(() => {
    setIsOrganizeModalOpen(false);
  }, []);

  const handleManageIssuesPress = useCallback(() => {
    setIsManageIssuesOpen(true);
  }, []);

  const handleManageIssuesModalClose = useCallback(() => {
    setIsManageIssuesOpen(false);
  }, []);

  const handleHistoryPress = useCallback(() => {
    setIsHistoryModalOpen(true);
  }, []);

  const handleHistoryModalClose = useCallback(() => {
    setIsHistoryModalOpen(false);
  }, []);

  const handleInteractiveSearchPress = useCallback(() => {
    setIsInteractiveSearchModalOpen(true);
  }, []);

  const handleInteractiveSearchModalClose = useCallback(() => {
    setIsInteractiveSearchModalOpen(false);
  }, []);

  const handleSortPress = useCallback(
    (sortKey: string, sortDirection?: SortDirection) => {
      setIssueSort({
        sortKey,
        sortDirection,
      });
    },
    []
  );

  const handleTableOptionChange = useCallback(
    (payload: TableOptionsChangePayload) => {
      setIssueOptions(payload);
    },
    []
  );

  useEffect(() => {
    if (hasSetInitalExpand.current || items.length === 0) {
      return;
    }

    hasSetInitalExpand.current = true;

    const expand =
      items.some(
        (item) =>
          isAfter(item.airDateUtc) || isAfter(item.airDateUtc, { days: -30 })
      ) || items.every((item) => !item.airDateUtc);

    onExpandPress(seasonNumber, expand && seasonNumber > 0);
  }, [items, newspaperId, seasonNumber, onExpandPress]);

  useEffect(() => {
    if ((previousIssueFileCount ?? 0) > 0 && issueFileCount === 0) {
      setIsOrganizeModalOpen(false);
      setIsManageIssuesOpen(false);
    }
  }, [issueFileCount, previousIssueFileCount]);

  return (
    <div className={styles.season}>
      <div className={styles.header}>
        <div className={styles.left}>
          <MonitorToggleButton
            monitored={monitored}
            isDisabled={!newspaperMonitored && !monitored}
            isSaving={isTogglingSeasonMonitored}
            size={24}
            title={monitorSeasonLabel}
            onPress={handleMonitorSeasonPress}
          />

          <div className={styles.seasonInfo}>
            <div className={styles.seasonNumber}>{seasonNumberTitle}</div>
            {title ? (
              <div className={styles.seasonTitle} title={title}>
                {title}
              </div>
            ) : null}
          </div>

          <div className={styles.seasonStats}>
            <Popover
              className={styles.issueCountTooltip}
              canFlip={true}
              anchor={
                <SeasonProgressLabel
                  className={styles.seasonStatsLabel}
                  newspaperId={newspaperId}
                  seasonNumber={seasonNumber}
                  monitored={monitored}
                  issueCount={issueCount}
                  issueFileCount={issueFileCount}
                />
              }
              title={translate('SeasonInformation')}
              body={
                <div>
                  <SeasonInfo
                    totalIssueCount={totalIssueCount}
                    monitoredIssueCount={monitoredIssueCount}
                    issueFileCount={issueFileCount}
                    sizeOnDisk={sizeOnDisk}
                  />
                </div>
              }
              position={tooltipPositions.BOTTOM}
            />

            {sizeOnDisk ? (
              <Label
                className={styles.seasonStatsLabel}
                kind="default"
                size="large"
              >
                {formatBytes(sizeOnDisk)}
              </Label>
            ) : null}
          </div>
        </div>

        <Link
          className={styles.expandButton}
          aria-label={isExpanded ? hideIssuesLabel : showIssuesLabel}
          onPress={handleExpandPress}
        >
          <Icon
            className={styles.expandButtonIcon}
            name={isExpanded ? icons.COLLAPSE : icons.EXPAND}
            title={isExpanded ? hideIssuesLabel : showIssuesLabel}
            size={24}
          />
          {isSmallScreen ? null : <span>&nbsp;</span>}
        </Link>

        {isSmallScreen ? (
          <Menu
            className={styles.actionsMenu}
            alignMenu={align.RIGHT}
            enforceMaxHeight={false}
          >
            <MenuButton
              className={styles.actionsMenuButton}
              aria-label={seasonActionsLabel}
            >
              <Icon name={icons.ACTIONS} size={22} />
            </MenuButton>

            <MenuContent className={styles.actionsMenuContent}>
              <MenuItem
                isDisabled={
                  isSearching || !hasMonitoredIssues || !newspaperMonitored
                }
                aria-label={
                  hasMonitoredIssues && newspaperMonitored
                    ? searchSeasonLabel
                    : noMonitoredIssuesLabel
                }
                onPress={handleSearchPress}
              >
                <SpinnerIcon
                  className={styles.actionMenuIcon}
                  name={icons.SEARCH}
                  isSpinning={isSearching}
                />

                {translate('Search')}
              </MenuItem>

              <MenuItem
                isDisabled={!totalIssueCount}
                aria-label={interactiveSearchLabel}
                onPress={handleInteractiveSearchPress}
              >
                <Icon
                  className={styles.actionMenuIcon}
                  name={icons.INTERACTIVE}
                />

                {translate('InteractiveSearch')}
              </MenuItem>

              <MenuItem
                isDisabled={!issueFileCount}
                aria-label={previewRenameLabel}
                onPress={handleOrganizePress}
              >
                <Icon className={styles.actionMenuIcon} name={icons.ORGANIZE} />

                {translate('PreviewRename')}
              </MenuItem>

              <MenuItem
                isDisabled={!issueFileCount}
                aria-label={manageIssuesLabel}
                onPress={handleManageIssuesPress}
              >
                <Icon
                  className={styles.actionMenuIcon}
                  name={icons.EPISODE_FILE}
                />

                {translate('ManageIssues')}
              </MenuItem>

              <MenuItem
                isDisabled={!totalIssueCount}
                aria-label={historyLabel}
                onPress={handleHistoryPress}
              >
                <Icon className={styles.actionMenuIcon} name={icons.HISTORY} />

                {translate('History')}
              </MenuItem>
            </MenuContent>
          </Menu>
        ) : (
          <div className={styles.actions}>
            <SpinnerIconButton
              className={styles.actionButton}
              name={icons.SEARCH}
              title={
                hasMonitoredIssues && newspaperMonitored
                  ? searchSeasonLabel
                  : noMonitoredIssuesLabel
              }
              aria-label={
                hasMonitoredIssues && newspaperMonitored
                  ? searchSeasonLabel
                  : noMonitoredIssuesLabel
              }
              size={20}
              isSpinning={isSearching}
              isDisabled={
                isSearching || !hasMonitoredIssues || !newspaperMonitored
              }
              onPress={handleSearchPress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.INTERACTIVE}
              title={interactiveSearchLabel}
              aria-label={interactiveSearchLabel}
              size={20}
              isDisabled={!totalIssueCount}
              onPress={handleInteractiveSearchPress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.ORGANIZE}
              title={previewRenameLabel}
              aria-label={previewRenameLabel}
              size={20}
              isDisabled={!issueFileCount}
              onPress={handleOrganizePress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.EPISODE_FILE}
              title={manageIssuesLabel}
              aria-label={manageIssuesLabel}
              size={20}
              isDisabled={!issueFileCount}
              onPress={handleManageIssuesPress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.HISTORY}
              title={historyLabel}
              aria-label={historyLabel}
              size={20}
              isDisabled={!totalIssueCount}
              onPress={handleHistoryPress}
            />
          </div>
        )}
      </div>

      <div>
        {isExpanded ? (
          <div className={styles.issues}>
            {items.length ? (
              <Table
                columns={columns}
                sortKey={sortKey}
                sortDirection={sortDirection}
                onSortPress={handleSortPress}
                onTableOptionChange={handleTableOptionChange}
              >
                <TableBody>
                  {items.map((item) => {
                    return (
                      <IssueRow
                        key={item.id}
                        columns={columns}
                        {...item}
                        isSaving={
                          isToggling && togglingIssueIds.includes(item.id)
                        }
                        onMonitorIssuePress={handleMonitorIssuePress}
                      />
                    );
                  })}
                </TableBody>
              </Table>
            ) : (
              <div className={styles.noIssues}>
                {translate('NoIssuesInThisSeason')}
              </div>
            )}

            <div className={styles.collapseButtonContainer}>
              <IconButton
                iconClassName={styles.collapseButtonIcon}
                name={icons.COLLAPSE}
                size={20}
                title={hideIssuesLabel}
                aria-label={hideIssuesLabel}
                onPress={handleExpandPress}
              />
            </div>
          </div>
        ) : null}
      </div>

      <OrganizePreviewModal
        isOpen={isOrganizeModalOpen}
        newspaperId={newspaperId}
        seasonNumber={seasonNumber}
        onModalClose={handleOrganizeModalClose}
      />

      <InteractiveImportModal
        isOpen={isManageIssuesOpen}
        newspaperId={newspaperId}
        seasonNumber={seasonNumber}
        title={seasonNumberTitle}
        folder={path}
        optionsStore={manageIssuesOptionsStore}
        showNewspaper={false}
        allowNewspaperChange={false}
        showDelete={true}
        showImportMode={false}
        modalTitle={translate('ManageIssues')}
        onModalClose={handleManageIssuesModalClose}
      />

      <NewspaperHistoryModal
        isOpen={isHistoryModalOpen}
        newspaperId={newspaperId}
        seasonNumber={seasonNumber}
        onModalClose={handleHistoryModalClose}
      />

      <SeasonInteractiveSearchModal
        isOpen={isInteractiveSearchModalOpen}
        issueCount={totalIssueCount}
        newspaperId={newspaperId}
        seasonNumber={seasonNumber}
        onModalClose={handleInteractiveSearchModalClose}
      />
    </div>
  );
}

export default NewspaperDetailsSeason;
