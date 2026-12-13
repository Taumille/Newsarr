import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Link from 'Components/Link/Link';
import DeleteNewspaperModal from 'Newspaper/Delete/DeleteNewspaperModal';
import EditNewspaperModal from 'Newspaper/Edit/EditNewspaperModal';
import NewspaperIndexActions from 'Newspaper/Index/NewspaperIndexActions';
import NewspaperIndexTags from 'Newspaper/Index/NewspaperIndexTags';
import NewspaperIndexProgressBar from 'Newspaper/Index/ProgressBar/NewspaperIndexProgressBar';
import NewspaperIndexPosterSelect from 'Newspaper/Index/Select/NewspaperIndexPosterSelect';
import { NewspaperStatus, Statistics } from 'Newspaper/Newspaper';
import {
  ShowStatusMode,
  useNewspaperPosterOptions,
} from 'Newspaper/newspaperOptionsStore';
import NewspaperPoster from 'Newspaper/NewspaperPoster';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import getRelativeDate from 'Utilities/Date/getRelativeDate';
import getNewspaperPath from 'Utilities/Newspaper/getNewspaperPath';
import translate from 'Utilities/String/translate';
import useNewspaperIndexItem from '../useNewspaperIndexItem';
import NewspaperIndexPosterInfo from './NewspaperIndexPosterInfo';
import styles from './NewspaperIndexPoster.module.css';

interface NewspaperIndexPosterProps {
  newspaperId: number;
  sortKey: string;
  isSelectMode: boolean;
  posterWidth: number;
  posterHeight: number;
}

function getStatusBadge(
  status: NewspaperStatus,
  showStatuses: ShowStatusMode[]
) {
  if (status === 'deleted' && showStatuses.includes('deleted')) {
    return { label: translate('Deleted'), statusClass: styles.deleted };
  }

  if (status === 'continuing' && showStatuses.includes('continuing')) {
    return { label: translate('Continuing'), statusClass: styles.continuing };
  }

  if (status === 'upcoming' && showStatuses.includes('upcoming')) {
    return { label: translate('Upcoming'), statusClass: styles.upcoming };
  }

  if (status === 'ended' && showStatuses.includes('ended')) {
    return { label: translate('Ended'), statusClass: styles.ended };
  }

  return null;
}

function NewspaperIndexPoster(props: NewspaperIndexPosterProps) {
  const { newspaperId, sortKey, isSelectMode, posterWidth, posterHeight } =
    props;

  const {
    newspaper,
    qualityProfile,
    isRefreshingNewspaper,
    isSearchingNewspaper,
  } = useNewspaperIndexItem(newspaperId);

  const {
    detailedProgressBar,
    showTitle,
    showMonitored,
    showQualityProfile,
    showTags,
    showSearchAction,
    showStatuses,
  } = useNewspaperPosterOptions();

  const { showRelativeDates, shortDateFormat, longDateFormat, timeFormat } =
    useUiSettingsValues();

  const executeCommand = useExecuteCommand();
  const [hasPosterError, setHasPosterError] = useState(false);
  const [isEditNewspaperModalOpen, setIsEditNewspaperModalOpen] =
    useState(false);
  const [isDeleteNewspaperModalOpen, setIsDeleteNewspaperModalOpen] =
    useState(false);

  const onRefreshPress = useCallback(() => {
    executeCommand({
      name: CommandNames.RefreshNewspaper,
      newspaperIds: [newspaperId],
    });
  }, [newspaperId, executeCommand]);

  const onSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.NewspaperSearch,
      newspaperId,
    });
  }, [newspaperId, executeCommand]);

  const onPosterLoadError = useCallback(() => {
    setHasPosterError(true);
  }, [setHasPosterError]);

  const onPosterLoad = useCallback(() => {
    setHasPosterError(false);
  }, [setHasPosterError]);

  const onEditNewspaperPress = useCallback(() => {
    setIsEditNewspaperModalOpen(true);
  }, [setIsEditNewspaperModalOpen]);

  const onEditNewspaperModalClose = useCallback(() => {
    setIsEditNewspaperModalOpen(false);
  }, [setIsEditNewspaperModalOpen]);

  const onDeleteNewspaperPress = useCallback(() => {
    setIsEditNewspaperModalOpen(false);
    setIsDeleteNewspaperModalOpen(true);
  }, [setIsDeleteNewspaperModalOpen]);

  const onDeleteNewspaperModalClose = useCallback(() => {
    setIsDeleteNewspaperModalOpen(false);
  }, [setIsDeleteNewspaperModalOpen]);

  if (!newspaper) {
    return null;
  }

  const {
    title,
    monitored,
    status,
    path,
    titleSlug,
    originalCountry,
    originalLanguage,
    network,
    nextAiring,
    previousAiring,
    added,
    statistics = {} as Statistics,
    images,
    ratings,
    tags,
  } = newspaper;

  const {
    issueCount = 0,
    issueFileCount = 0,
    totalIssueCount = 0,
    sizeOnDisk = 0,
  } = statistics;

  const link = getNewspaperPath({ id: newspaperId, titleSlug });

  const elementStyle = {
    width: `${posterWidth}px`,
    height: `${posterHeight}px`,
  };

  const statusBadge = getStatusBadge(status, showStatuses);

  const monitoredLabel = monitored
    ? translate('Monitored')
    : translate('Unmonitored');

  return (
    <div className={styles.content}>
      <div className={styles.posterContainer} title={title}>
        {isSelectMode ? (
          <NewspaperIndexPosterSelect
            newspaperId={newspaperId}
            titleSlug={titleSlug}
          />
        ) : null}

        <div className={styles.controls}>
          <NewspaperIndexActions
            title={title}
            className={styles.action}
            showSearchAction={showSearchAction}
            isRefreshingNewspaper={isRefreshingNewspaper}
            isSearchingNewspaper={isSearchingNewspaper}
            tabIndex={-1}
            onRefreshPress={onRefreshPress}
            onSearchPress={onSearchPress}
            onEditNewspaperPress={onEditNewspaperPress}
          />
        </div>

        {statusBadge ? (
          <div
            className={classNames(styles.status, statusBadge.statusClass)}
            title={statusBadge.label}
          >
            <span className={styles.statusLabel}>{statusBadge.label}</span>
          </div>
        ) : null}

        <Link className={styles.link} style={elementStyle} to={link}>
          <NewspaperPoster
            style={elementStyle}
            images={images}
            size={250}
            lazy={false}
            overflow={true}
            title={title}
            onError={onPosterLoadError}
            onLoad={onPosterLoad}
          />

          {hasPosterError ? (
            <div className={styles.overlayTitle}>{title}</div>
          ) : null}
        </Link>
      </div>

      <NewspaperIndexProgressBar
        newspaperId={newspaperId}
        monitored={monitored}
        status={status}
        issueCount={issueCount}
        issueFileCount={issueFileCount}
        totalIssueCount={totalIssueCount}
        width={posterWidth}
        detailedProgressBar={detailedProgressBar}
        isStandalone={false}
      />

      {showTitle ? (
        <div className={styles.title} title={title}>
          {title}
        </div>
      ) : null}

      {showMonitored || (showQualityProfile && !!qualityProfile?.name) ? (
        <div className={styles.meta}>
          {showMonitored ? monitoredLabel : null}

          {showMonitored && showQualityProfile && !!qualityProfile?.name ? (
            <span className={styles.metaSep}> · </span>
          ) : null}
          {showQualityProfile && !!qualityProfile?.name
            ? qualityProfile.name
            : null}
        </div>
      ) : null}

      {nextAiring ? (
        <div
          className={styles.nextAiring}
          title={`${translate('NextAiring')}: ${formatDateTime(
            nextAiring,
            longDateFormat,
            timeFormat
          )}`}
        >
          {getRelativeDate({
            date: nextAiring,
            shortDateFormat,
            showRelativeDates,
            timeFormat,
            timeForToday: true,
          })}
        </div>
      ) : null}

      {showTags && tags.length ? (
        <div className={styles.tags}>
          <NewspaperIndexTags tags={tags} />
        </div>
      ) : null}

      <NewspaperIndexPosterInfo
        originalCountry={originalCountry}
        originalLanguage={originalLanguage}
        network={network}
        previousAiring={previousAiring}
        added={added}
        sizeOnDisk={sizeOnDisk}
        path={path}
        qualityProfile={qualityProfile}
        showQualityProfile={showQualityProfile}
        showRelativeDates={showRelativeDates}
        sortKey={sortKey}
        shortDateFormat={shortDateFormat}
        longDateFormat={longDateFormat}
        timeFormat={timeFormat}
        tags={tags}
        showTags={showTags}
        ratings={ratings}
      />

      <EditNewspaperModal
        isOpen={isEditNewspaperModalOpen}
        newspaperId={newspaperId}
        onModalClose={onEditNewspaperModalClose}
        onDeleteNewspaperPress={onDeleteNewspaperPress}
      />

      <DeleteNewspaperModal
        isOpen={isDeleteNewspaperModalOpen}
        newspaperId={newspaperId}
        onModalClose={onDeleteNewspaperModalClose}
      />
    </div>
  );
}

export default NewspaperIndexPoster;
