import classNames from 'classnames';
import moment from 'moment-timezone';
import React, {
  useCallback,
  useEffect,
  useLayoutEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import CommandNames from 'Commands/CommandNames';
import { useCommands, useExecuteCommand } from 'Commands/useCommands';
import Alert from 'Components/Alert';
import HeartRating from 'Components/HeartRating';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import MetadataAttribution from 'Components/MetadataAttribution';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import { OverflowDivider } from 'Components/Page/Toolbar/Overflow';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import PageToolbarSeparator from 'Components/Page/Toolbar/PageToolbarSeparator';
import PageToolbarSpacer from 'Components/Page/Toolbar/PageToolbarSpacer';
import ToolbarItem from 'Components/Page/Toolbar/ToolbarItem';
import Popover from 'Components/Tooltip/Popover';
import Tooltip from 'Components/Tooltip/Tooltip';
import useIssues from 'Issue/useIssues';
import useIssueFiles from 'IssueFile/useIssueFiles';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { icons, kinds, sizes, tooltipPositions } from 'Helpers/Props';
import InteractiveImportModal from 'InteractiveImport/InteractiveImportModal';
import { manageIssuesOptionsStore } from 'InteractiveImport/interactiveImportOptionsStore';
import useCountryName from 'Internationalization/useCountryName';
import OrganizePreviewModal from 'Organize/OrganizePreviewModal';
import DeleteNewspaperModal from 'Newspaper/Delete/DeleteNewspaperModal';
import EditNewspaperModal from 'Newspaper/Edit/EditNewspaperModal';
import NewspaperHistoryModal from 'Newspaper/History/NewspaperHistoryModal';
import MonitoringOptionsModal from 'Newspaper/MonitoringOptions/MonitoringOptionsModal';
import { Image, NewspaperStatus, Statistics } from 'Newspaper/Newspaper';
import NewspaperGenres from 'Newspaper/NewspaperGenres';
import NewspaperPoster from 'Newspaper/NewspaperPoster';
import { getNewspaperStatusDetails } from 'Newspaper/NewspaperStatus';
import {
  useNewspaperIndex,
  useSingleNewspaper,
  useToggleNewspaperMonitored,
} from 'Newspaper/useNewspaper';
import QualityProfileName from 'Settings/Profiles/Quality/QualityProfileName';
import { findCommand, isCommandExecuting } from 'Utilities/Command';
import formatBytes from 'Utilities/Number/formatBytes';
import {
  registerPagePopulator,
  unregisterPagePopulator,
} from 'Utilities/pagePopulator';
import filterAlternateTitles from 'Utilities/Newspaper/filterAlternateTitles';
import getNewspaperPath from 'Utilities/Newspaper/getNewspaperPath';
import translate from 'Utilities/String/translate';
import toggleSelected from 'Utilities/Table/toggleSelected';
import NewspaperAlternateTitles from './NewspaperAlternateTitles';
import NewspaperDetailsLinks from './NewspaperDetailsLinks';
import NewspaperDetailsPath from './NewspaperDetailsPath';
import NewspaperDetailsProvider from './NewspaperDetailsProvider';
import NewspaperDetailsSeason from './NewspaperDetailsSeason';
import NewspaperProgressLabel from './NewspaperProgressLabel';
import NewspaperTags from './NewspaperTags';
import styles from './NewspaperDetails.module.css';

function getFanartUrl(images: Image[]) {
  return images.find((image) => image.coverType === 'fanart')?.url;
}

function getDateYear(date: string) {
  return moment.utc(date).format('YYYY');
}

function getRunningYears(
  status: NewspaperStatus,
  year: number,
  lastAired: string | undefined
) {
  if (year === 0) {
    return null;
  }

  return status === 'ended' && lastAired
    ? `${year}-${getDateYear(lastAired)}`
    : `${year}-`;
}

interface ExpandedState {
  allExpanded: boolean;
  allCollapsed: boolean;
  seasons: Record<number, boolean>;
}

interface NewspaperDetailsProps {
  newspaperId: number;
}

function NewspaperDetails({ newspaperId }: NewspaperDetailsProps) {
  const executeCommand = useExecuteCommand();

  const newspaper = useSingleNewspaper(newspaperId);
  const { toggleNewspaperMonitored, isTogglingNewspaperMonitored } =
    useToggleNewspaperMonitored(newspaperId);
  const { data: allNewspaper } = useNewspaperIndex();

  const monitored = newspaper?.monitored ?? false;

  const {
    isFetching: isIssuesFetching,
    isFetched: isIssuesFetched,
    error: issuesError,
    data,
    refetch: refetchIssues,
  } = useIssues({ newspaperId });

  const { hasIssues, hasMonitoredIssues } = useMemo(() => {
    return {
      hasIssues: data.length > 0,
      hasMonitoredIssues: data.some((e) => e.monitored),
    };
  }, [data]);

  const {
    isFetching: isIssueFilesFetching,
    isFetched: isIssueFilesFetched,
    error: issueFilesError,
    hasIssueFiles,
    refetch: refetchIssueFiles,
  } = useIssueFiles({ newspaperId });

  const { data: commands } = useCommands();

  const { isRefreshing, isRenaming, isSearching } = useMemo(() => {
    const newspaperRefreshingCommand = findCommand(commands, {
      name: CommandNames.RefreshNewspaper,
    });

    const isNewspaperRefreshingCommandExecuting = isCommandExecuting(
      newspaperRefreshingCommand
    );

    const allNewspaperRefreshing =
      isNewspaperRefreshingCommandExecuting &&
      newspaperRefreshingCommand &&
      (!('newspaperIds' in newspaperRefreshingCommand.body) ||
        newspaperRefreshingCommand.body.newspaperIds.length === 0);

    const isNewspaperRefreshing =
      isNewspaperRefreshingCommandExecuting &&
      newspaperRefreshingCommand &&
      'newspaperIds' in newspaperRefreshingCommand.body &&
      newspaperRefreshingCommand.body.newspaperIds.includes(newspaperId);

    const isSearchingExecuting = isCommandExecuting(
      findCommand(commands, {
        name: CommandNames.NewspaperSearch,
        newspaperId,
      })
    );

    const isRenamingFiles = isCommandExecuting(
      findCommand(commands, {
        name: CommandNames.RenameFiles,
        newspaperId,
      })
    );

    const isRenamingNewspaperCommand = findCommand(commands, {
      name: CommandNames.RenameNewspaper,
    });

    const isRenamingNewspaper =
      isCommandExecuting(isRenamingNewspaperCommand) &&
      isRenamingNewspaperCommand &&
      'newspaperIds' in isRenamingNewspaperCommand.body &&
      isRenamingNewspaperCommand.body.newspaperIds.includes(newspaperId);

    return {
      isRefreshing: isNewspaperRefreshing || allNewspaperRefreshing,
      isRenaming: isRenamingFiles || isRenamingNewspaper,
      isSearching: isSearchingExecuting,
    };
  }, [newspaperId, commands]);

  const { nextNewspaper, previousNewspaper } = useMemo(() => {
    const newspaperIndex = allNewspaper.findIndex((newspaper) => newspaper.id === newspaperId);

    if (newspaperIndex === -1) {
      return {
        nextNewspaper: undefined,
        previousNewspaper: undefined,
      };
    }

    const nextNewspaper = allNewspaper[newspaperIndex + 1] ?? allNewspaper[0];
    const previousNewspaper =
      allNewspaper[newspaperIndex - 1] ?? allNewspaper[allNewspaper.length - 1];

    return {
      nextNewspaper: {
        id: nextNewspaper.id,
        title: nextNewspaper.title,
        titleSlug: nextNewspaper.titleSlug,
      },
      previousNewspaper: {
        id: previousNewspaper.id,
        title: previousNewspaper.title,
        titleSlug: previousNewspaper.titleSlug,
      },
    };
  }, [newspaperId, allNewspaper]);

  const [isOrganizeModalOpen, setIsOrganizeModalOpen] = useState(false);
  const [isManageIssuesOpen, setIsManageIssuesOpen] = useState(false);
  const [isEditNewspaperModalOpen, setIsEditNewspaperModalOpen] = useState(false);
  const [isDeleteNewspaperModalOpen, setIsDeleteNewspaperModalOpen] = useState(false);
  const [isOverviewExpanded, setIsOverviewExpanded] = useState(false);

  const handleToggleOverview = useCallback(() => {
    setIsOverviewExpanded((value) => !value);
  }, []);
  const [isNewspaperHistoryModalOpen, setIsNewspaperHistoryModalOpen] =
    useState(false);
  const [isMonitorOptionsModalOpen, setIsMonitorOptionsModalOpen] =
    useState(false);
  const [expandedState, setExpandedState] = useState<ExpandedState>({
    allExpanded: false,
    allCollapsed: false,
    seasons: {},
  });
  const wasRefreshing = usePrevious(isRefreshing);
  const wasRenaming = usePrevious(isRenaming);

  const alternateTitles = useMemo(() => {
    if (!newspaper) {
      return [];
    }

    return filterAlternateTitles(
      newspaper.alternateTitles,
      newspaper.title,
      newspaper.useSceneNumbering
    );
  }, [newspaper]);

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

  const handleEditNewspaperPress = useCallback(() => {
    setIsEditNewspaperModalOpen(true);
  }, []);

  const handleEditNewspaperModalClose = useCallback(() => {
    setIsEditNewspaperModalOpen(false);
  }, []);

  const handleDeleteNewspaperPress = useCallback(() => {
    setIsEditNewspaperModalOpen(false);
    setIsDeleteNewspaperModalOpen(true);
  }, []);

  const handleDeleteNewspaperModalClose = useCallback(() => {
    setIsDeleteNewspaperModalOpen(false);
  }, []);

  const handleNewspaperHistoryPress = useCallback(() => {
    setIsNewspaperHistoryModalOpen(true);
  }, []);

  const handleNewspaperHistoryModalClose = useCallback(() => {
    setIsNewspaperHistoryModalOpen(false);
  }, []);

  const handleMonitorOptionsPress = useCallback(() => {
    setIsMonitorOptionsModalOpen(true);
  }, []);

  const handleMonitorOptionsClose = useCallback(() => {
    setIsMonitorOptionsModalOpen(false);
  }, []);

  const handleExpandAllPress = useCallback(() => {
    const expandAll = !expandedState.allExpanded;

    const newSeasons = Object.keys(expandedState.seasons).reduce<
      Record<number | string, boolean>
    >((acc, item) => {
      acc[item] = expandAll;
      return acc;
    }, {});

    setExpandedState({
      allExpanded: expandAll,
      allCollapsed: !expandAll,
      seasons: newSeasons,
    });
  }, [expandedState]);

  const handleExpandPress = useCallback(
    (seasonNumber: number, isExpanded: boolean) => {
      setExpandedState((state) => {
        const { allExpanded, allCollapsed } = state;

        const convertedState = {
          allSelected: allExpanded,
          allUnselected: allCollapsed,
          selectedState: state.seasons,
          lastToggled: null,
        };

        const newState = toggleSelected(
          convertedState,
          [],
          seasonNumber,
          isExpanded,
          false
        );

        return {
          allExpanded: newState.allSelected,
          allCollapsed: newState.allUnselected,
          seasons: newState.selectedState,
        };
      });
    },
    []
  );

  const handleMonitorToggle = useCallback(() => {
    toggleNewspaperMonitored({
      monitored: !monitored,
    });
  }, [toggleNewspaperMonitored, monitored]);

  const handleRefreshPress = useCallback(() => {
    executeCommand({
      name: CommandNames.RefreshNewspaper,
      newspaperId,
    });
  }, [newspaperId, executeCommand]);

  const handleSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.NewspaperSearch,
      newspaperId,
    });
  }, [newspaperId, executeCommand]);

  const populate = useCallback(() => {
    refetchIssues();
    refetchIssueFiles();
  }, [refetchIssues, refetchIssueFiles]);

  const originalCountryName = useCountryName(newspaper?.originalCountry);

  useEffect(() => {
    populate();
  }, [populate]);

  useEffect(() => {
    registerPagePopulator(populate, ['newspaperUpdated']);

    return () => {
      unregisterPagePopulator(populate);
    };
  }, [populate]);

  useEffect(() => {
    if ((!isRefreshing && wasRefreshing) || (!isRenaming && wasRenaming)) {
      populate();
    }
  }, [isRefreshing, wasRefreshing, isRenaming, wasRenaming, populate]);

  const overviewRef = useRef<HTMLParagraphElement>(null);
  const [isOverviewClamped, setIsOverviewClamped] = useState(false);

  useLayoutEffect(() => {
    const element = overviewRef.current;

    if (!element) {
      return;
    }

    const compute = () =>
      setIsOverviewClamped(
        !isOverviewExpanded && element.scrollHeight > element.clientHeight
      );

    compute();

    const observer = new ResizeObserver(compute);
    observer.observe(element);

    return () => observer.disconnect();
  }, [newspaper?.overview, isOverviewExpanded]);

  let expandIcon = icons.EXPAND_INDETERMINATE;

  if (expandedState.allExpanded) {
    expandIcon = icons.COLLAPSE;
  } else if (expandedState.allCollapsed) {
    expandIcon = icons.EXPAND;
  }

  if (!newspaper) {
    return null;
  }

  const {
    tvdbId,
    tvMazeId,
    imdbId,
    tmdbId,
    title,
    runtime,
    ratings,
    path,
    pendingPath,
    statistics = {} as Statistics,
    qualityProfileId,
    language,
    status,
    network,
    originalLanguage,
    overview,
    images,
    seasons,
    seasonType,
    seasonTypes,
    genres,
    tags,
    year,
    lastAired,
  } = newspaper;

  const { issueCount = 0, issueFileCount = 0, sizeOnDisk = 0 } = statistics;

  const statusDetails = getNewspaperStatusDetails(status);
  const runningYears = getRunningYears(status, year, lastAired);

  let issueFilesCountMessage = translate('NewspaperDetailsNoIssueFiles');

  if (issueFileCount === 1) {
    issueFilesCountMessage = translate('NewspaperDetailsOneIssueFile');
  } else if (issueFileCount > 1) {
    issueFilesCountMessage = translate('NewspaperDetailsCountIssueFiles', {
      issueFileCount,
    });
  }

  const fanartUrl = getFanartUrl(images);
  const isFetching = isIssuesFetching || isIssueFilesFetching;
  const isPopulated = isIssuesFetched && isIssueFilesFetched;

  return (
    <NewspaperDetailsProvider newspaperId={newspaperId}>
      <PageContent title={title}>
        <PageToolbar>
          <ToolbarItem
            id="refresh"
            priority={1}
            groupId="left-a"
            label={translate('RefreshAndScan')}
            iconName={icons.REFRESH}
            spinningName={icons.REFRESH}
            title={translate('RefreshAndScanTooltip')}
            isSpinning={isRefreshing}
            onPress={handleRefreshPress}
          />

          <ToolbarItem
            id="search-monitored"
            priority={1}
            groupId="left-a"
            label={translate('SearchMonitored')}
            iconName={icons.SEARCH}
            isDisabled={!monitored || !hasMonitoredIssues || !hasIssues}
            isSpinning={isSearching}
            title={
              hasMonitoredIssues
                ? undefined
                : translate('NoMonitoredIssues')
            }
            onPress={handleSearchPress}
          />

          <OverflowDivider groupId="left-a">
            <PageToolbarSeparator />
          </OverflowDivider>

          <ToolbarItem
            id="preview-rename"
            priority={1}
            groupId="left-b"
            label={translate('PreviewRename')}
            iconName={icons.ORGANIZE}
            isDisabled={!hasIssueFiles}
            onPress={handleOrganizePress}
          />

          <ToolbarItem
            id="manage-issues"
            priority={1}
            groupId="left-b"
            label={translate('ManageIssues')}
            iconName={icons.EPISODE_FILE}
            onPress={handleManageIssuesPress}
          />

          <ToolbarItem
            id="history"
            priority={1}
            groupId="left-b"
            label={translate('History')}
            iconName={icons.HISTORY}
            isDisabled={!hasIssues}
            onPress={handleNewspaperHistoryPress}
          />

          <OverflowDivider groupId="left-b">
            <PageToolbarSeparator />
          </OverflowDivider>

          <ToolbarItem
            id="issue-monitoring"
            priority={1}
            groupId="left-c"
            label={translate('IssueMonitoring')}
            iconName={icons.MONITORED}
            onPress={handleMonitorOptionsPress}
          />

          <ToolbarItem
            id="edit"
            priority={1}
            groupId="left-c"
            label={translate('Edit')}
            iconName={icons.EDIT}
            onPress={handleEditNewspaperPress}
          />

          <ToolbarItem
            id="delete"
            priority={1}
            groupId="left-c"
            label={translate('Delete')}
            iconName={icons.DELETE}
            onPress={handleDeleteNewspaperPress}
          />

          <PageToolbarSpacer />

          <ToolbarItem
            id="expand-all"
            priority={2}
            groupId="right"
            label={
              expandedState.allExpanded
                ? translate('CollapseAll')
                : translate('ExpandAll')
            }
            iconName={expandIcon}
            onPress={handleExpandAllPress}
          />
        </PageToolbar>

        <PageContentBody innerClassName={styles.innerContentBody}>
          <div className={styles.header}>
            <div
              className={styles.backdrop}
              style={
                fanartUrl ? { backgroundImage: `url(${fanartUrl})` } : undefined
              }
            >
              <div className={styles.backdropOverlay} />
            </div>

            <div className={styles.headerContent}>
              <NewspaperPoster
                className={styles.poster}
                images={images}
                size={500}
                lazy={false}
                title={title}
              />

              <div className={styles.info}>
                <div className={styles.titleRow}>
                  <div className={styles.titleContainer}>
                    <div className={styles.title}>{title}</div>

                    {alternateTitles.length ? (
                      <div className={styles.alternateTitlesIconContainer}>
                        <Popover
                          anchor={
                            <Icon name={icons.ALTERNATE_TITLES} size={18} />
                          }
                          title={translate('AlternateTitles')}
                          body={
                            <NewspaperAlternateTitles
                              alternateTitles={alternateTitles}
                            />
                          }
                          position={tooltipPositions.BOTTOM}
                        />
                      </div>
                    ) : null}
                  </div>

                  <div className={styles.newspaperNavigationButtons}>
                    {previousNewspaper ? (
                      <IconButton
                        className={styles.newspaperNavigationButton}
                        name={icons.ARROW_LEFT}
                        size={24}
                        title={translate('NewspaperDetailsGoTo', {
                          title: previousNewspaper.title,
                        })}
                        aria-label={translate('NewspaperDetailsGoTo', {
                          title: previousNewspaper.title,
                        })}
                        to={getNewspaperPath(previousNewspaper)}
                      />
                    ) : null}

                    {nextNewspaper ? (
                      <IconButton
                        className={styles.newspaperNavigationButton}
                        name={icons.ARROW_RIGHT}
                        size={24}
                        title={translate('NewspaperDetailsGoTo', {
                          title: nextNewspaper.title,
                        })}
                        aria-label={translate('NewspaperDetailsGoTo', {
                          title: nextNewspaper.title,
                        })}
                        to={getNewspaperPath(nextNewspaper)}
                      />
                    ) : null}
                  </div>
                </div>

                <div className={styles.details}>
                  {runtime ? (
                    <span className={styles.runtime}>
                      {translate('NewspaperDetailsRuntime', { runtime })}
                    </span>
                  ) : null}

                  {ratings.value ? (
                    <HeartRating rating={ratings.value} votes={ratings.votes} />
                  ) : null}

                  {genres.length ? (
                    <NewspaperGenres className={styles.genres} genres={genres} />
                  ) : null}

                  {runningYears ? <span>{runningYears}</span> : null}
                </div>

                <div className={styles.detailsChips}>
                  <div className={styles.chipsRow}>
                    <Link
                      className={styles.monitoredToggle}
                      isDisabled={isTogglingNewspaperMonitored}
                      aria-pressed={monitored}
                      onPress={handleMonitorToggle}
                    >
                      <Label
                        className={styles.detailsLabel}
                        size={sizes.LARGE}
                        icon={icons.MONITORED}
                        iconFilled={monitored}
                        interactive={true}
                      >
                        <span className={styles.monitoredText}>
                          {monitored
                            ? translate('Monitored')
                            : translate('Unmonitored')}
                        </span>
                      </Label>
                    </Link>

                    <Tooltip
                      anchor={
                        <Label
                          className={styles.detailsLabel}
                          size={sizes.LARGE}
                          icon={icons.EXTERNAL_LINK}
                          interactive={true}
                        >
                          <span className={styles.links}>
                            {translate('Links')}
                          </span>
                        </Label>
                      }
                      contentRole="dialog"
                      tooltip={
                        <NewspaperDetailsLinks
                          tvdbId={tvdbId}
                          tvMazeId={tvMazeId}
                          imdbId={imdbId}
                          tmdbId={tmdbId}
                        />
                      }
                      kind={kinds.DEFAULT}
                      position={tooltipPositions.BOTTOM}
                    />

                    {tags.length ? (
                      <Tooltip
                        anchor={
                          <Label
                            className={styles.detailsLabel}
                            size={sizes.LARGE}
                            icon={icons.TAGS}
                            interactive={true}
                          >
                            <span className={styles.tags}>
                              {translate('Tags')}
                            </span>
                          </Label>
                        }
                        tooltip={<NewspaperTags newspaperId={newspaperId} />}
                        kind={kinds.DEFAULT}
                        position={tooltipPositions.BOTTOM}
                      />
                    ) : null}
                  </div>

                  <div className={styles.chipsRow}>
                    <NewspaperProgressLabel
                      className={styles.newspaperProgressLabel}
                      newspaperId={newspaperId}
                      monitored={monitored}
                      issueCount={issueCount}
                      issueFileCount={issueFileCount}
                    />

                    <Tooltip
                      accessibleLabel={translate('SizeOnDisk')}
                      anchor={
                        <Label
                          className={styles.detailsLabel}
                          size={sizes.LARGE}
                          icon={icons.DRIVE}
                        >
                          <span className={styles.sizeOnDisk}>
                            {formatBytes(sizeOnDisk)}
                          </span>
                        </Label>
                      }
                      tooltip={<span>{issueFilesCountMessage}</span>}
                      kind={kinds.DEFAULT}
                      position={tooltipPositions.BOTTOM}
                    />

                    <Label
                      className={styles.detailsLabel}
                      title={translate('QualityProfile')}
                      size={sizes.LARGE}
                      icon={icons.PROFILE}
                    >
                      <span className={styles.qualityProfileName}>
                        <QualityProfileName
                          qualityProfileId={qualityProfileId}
                        />
                      </span>
                    </Label>

                    <Label
                      className={styles.detailsLabel}
                      title={translate('SeasonType')}
                      size={sizes.LARGE}
                      icon={icons.SEASON_TYPE}
                    >
                      <span className={styles.seasonTypeName}>
                        {seasonTypes.find((s) => s.type === seasonType)?.name ??
                          seasonType}
                      </span>
                    </Label>

                    <Label
                      className={styles.detailsLabel}
                      title={translate('Language')}
                      size={sizes.LARGE}
                      icon={icons.LANGUAGE}
                    >
                      <span className={styles.languageName}>
                        {language.name}
                      </span>
                    </Label>

                    <Label
                      className={styles.detailsLabel}
                      title={statusDetails.message}
                      size={sizes.LARGE}
                      kind={status === 'deleted' ? kinds.INVERSE : undefined}
                      icon={statusDetails.icon}
                    >
                      <span className={styles.statusName}>
                        {statusDetails.title}
                      </span>
                    </Label>

                    {originalLanguage?.name ? (
                      <Label
                        className={styles.detailsLabel}
                        title={translate('OriginalLanguage')}
                        size={sizes.LARGE}
                        icon={icons.LANGUAGE}
                      >
                        <span className={styles.originalLanguageName}>
                          {originalLanguage.name}
                        </span>
                      </Label>
                    ) : null}

                    {originalCountryName ? (
                      <Label
                        className={styles.detailsLabel}
                        title={translate('OriginalCountry')}
                        size={sizes.LARGE}
                        icon={icons.GLOBE}
                      >
                        <span className={styles.originalCountry}>
                          {originalCountryName}
                        </span>
                      </Label>
                    ) : null}

                    {network ? (
                      <Label
                        className={styles.detailsLabel}
                        title={translate('Network')}
                        size={sizes.LARGE}
                        icon={icons.NETWORK}
                      >
                        <span className={styles.network}>{network}</span>
                      </Label>
                    ) : null}
                  </div>
                </div>

                <div className={styles.heroFooter}>
                  <NewspaperDetailsPath path={path} pendingPath={pendingPath} />

                  <MetadataAttribution />
                </div>
              </div>
            </div>
          </div>

          <div className={styles.contentContainer}>
            {overview ? (
              <section className={styles.overviewSection}>
                <div className={styles.overviewFrame} aria-hidden="true">
                  <span className={styles.overviewLabel}>
                    {translate('Overview')}
                  </span>
                </div>

                <p
                  ref={overviewRef}
                  className={classNames(
                    styles.overview,
                    !isOverviewExpanded && styles.overviewClamped
                  )}
                >
                  {overview}
                </p>

                {isOverviewClamped || isOverviewExpanded ? (
                  <Link
                    className={styles.overviewToggle}
                    onPress={handleToggleOverview}
                  >
                    {isOverviewExpanded ? translate('Less') : translate('More')}
                  </Link>
                ) : null}
              </section>
            ) : null}

            {!isPopulated && !issuesError && !issueFilesError ? (
              <LoadingIndicator />
            ) : null}

            {!isFetching && issuesError ? (
              <Alert kind={kinds.DANGER}>
                {translate('IssuesLoadError')}
              </Alert>
            ) : null}

            {!isFetching && issueFilesError ? (
              <Alert kind={kinds.DANGER}>
                {translate('IssueFilesLoadError')}
              </Alert>
            ) : null}

            {isPopulated && !!seasons.length ? (
              <div>
                {seasons
                  .slice(0)
                  .reverse()
                  .map((season) => {
                    return (
                      <NewspaperDetailsSeason
                        key={season.seasonNumber}
                        newspaperId={newspaperId}
                        {...season}
                        isExpanded={expandedState.seasons[season.seasonNumber]}
                        onExpandPress={handleExpandPress}
                      />
                    );
                  })}
              </div>
            ) : null}

            {isPopulated && !seasons.length ? (
              <Alert kind={kinds.WARNING}>
                {translate('NoIssueInformation')}
              </Alert>
            ) : null}
          </div>

          <OrganizePreviewModal
            isOpen={isOrganizeModalOpen}
            newspaperId={newspaperId}
            onModalClose={handleOrganizeModalClose}
          />

          <InteractiveImportModal
            isOpen={isManageIssuesOpen}
            newspaperId={newspaperId}
            title={title}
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
            isOpen={isNewspaperHistoryModalOpen}
            newspaperId={newspaperId}
            onModalClose={handleNewspaperHistoryModalClose}
          />

          <EditNewspaperModal
            isOpen={isEditNewspaperModalOpen}
            newspaperId={newspaperId}
            onModalClose={handleEditNewspaperModalClose}
            onDeleteNewspaperPress={handleDeleteNewspaperPress}
          />

          <DeleteNewspaperModal
            isOpen={isDeleteNewspaperModalOpen}
            newspaperId={newspaperId}
            onModalClose={handleDeleteNewspaperModalClose}
          />

          <MonitoringOptionsModal
            isOpen={isMonitorOptionsModalOpen}
            newspaperId={newspaperId}
            onModalClose={handleMonitorOptionsClose}
          />
        </PageContentBody>
      </PageContent>
    </NewspaperDetailsProvider>
  );
}

export default NewspaperDetails;
