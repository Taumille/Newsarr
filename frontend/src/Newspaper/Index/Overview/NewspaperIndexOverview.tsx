import classNames from 'classnames';
import React, { useCallback, useMemo, useState } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Link from 'Components/Link/Link';
import useMeasure from 'Helpers/Hooks/useMeasure';
import DeleteNewspaperModal from 'Newspaper/Delete/DeleteNewspaperModal';
import EditNewspaperModal from 'Newspaper/Edit/EditNewspaperModal';
import NewspaperIndexProgressBar from 'Newspaper/Index/ProgressBar/NewspaperIndexProgressBar';
import NewspaperIndexPosterSelect from 'Newspaper/Index/Select/NewspaperIndexPosterSelect';
import NewspaperIndexActions from 'Newspaper/Index/NewspaperIndexActions';
import { NewspaperStatus, Statistics } from 'Newspaper/Newspaper';
import { useNewspaperOverviewOptions } from 'Newspaper/newspaperOptionsStore';
import NewspaperPoster from 'Newspaper/NewspaperPoster';
import getNewspaperPath from 'Utilities/Newspaper/getNewspaperPath';
import translate from 'Utilities/String/translate';
import useNewspaperIndexItem from '../useNewspaperIndexItem';
import { ROW_BORDER, ROW_VERTICAL_PADDING } from './overviewLayout';
import NewspaperIndexOverviewInfo from './NewspaperIndexOverviewInfo';
import styles from './NewspaperIndexOverview.module.css';

// Mirrors .synopsis font-size/line-height in NewspaperIndexOverview.css.
const SYNOPSIS_FONT_SIZE = 13.5;
const SYNOPSIS_LINE_HEIGHT = 1.6;

const TITLE_HEIGHT = 38;
const CHIP_STRIP_HEIGHT = 28;

interface NewspaperIndexOverviewProps {
  newspaperId: number;
  sortKey: string;
  posterWidth: number;
  posterHeight: number;
  rowHeight: number;
  isSelectMode: boolean;
}

function getStatusBadge(status: NewspaperStatus) {
  switch (status) {
    case 'deleted':
      return { label: translate('Deleted'), statusClass: styles.deleted };
    case 'continuing':
      return { label: translate('Continuing'), statusClass: styles.continuing };
    case 'upcoming':
      return { label: translate('Upcoming'), statusClass: styles.upcoming };
    case 'ended':
      return { label: translate('Ended'), statusClass: styles.ended };
    default:
      return null;
  }
}

function NewspaperIndexOverview(props: NewspaperIndexOverviewProps) {
  const {
    newspaperId,
    sortKey,
    posterWidth,
    posterHeight,
    rowHeight,
    isSelectMode,
  } = props;

  const { newspaper, qualityProfile, isRefreshingNewspaper, isSearchingNewspaper } =
    useNewspaperIndexItem(newspaperId);

  const overviewOptions = useNewspaperOverviewOptions();

  const executeCommand = useExecuteCommand();
  const [isEditNewspaperModalOpen, setIsEditNewspaperModalOpen] = useState(false);
  const [isDeleteNewspaperModalOpen, setIsDeleteNewspaperModalOpen] = useState(false);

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

  const contentHeight = useMemo(() => {
    return rowHeight - (ROW_VERTICAL_PADDING * 2 + ROW_BORDER);
  }, [rowHeight]);

  const [chipStripRef, chipStripBounds] = useMeasure();
  const chipStripHeight = chipStripBounds.height || CHIP_STRIP_HEIGHT;

  const synopsisLines = Math.max(
    1,
    Math.floor(
      (contentHeight - TITLE_HEIGHT - chipStripHeight) /
        (SYNOPSIS_FONT_SIZE * SYNOPSIS_LINE_HEIGHT)
    )
  );

  if (!newspaper) {
    return null;
  }

  const {
    title,
    monitored,
    status,
    path,
    titleSlug,
    nextAiring,
    previousAiring,
    added,
    overview,
    statistics = {} as Statistics,
    images,
    tags,
    network,
  } = newspaper;

  const {
    seasonCount = 0,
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

  const statusBadge = getStatusBadge(status);

  return (
    <div>
      <div className={styles.content}>
        <div className={styles.poster}>
          <div className={styles.posterContainer}>
            {isSelectMode ? (
              <NewspaperIndexPosterSelect
                newspaperId={newspaperId}
                titleSlug={titleSlug}
              />
            ) : null}

            {statusBadge ? (
              <div
                className={classNames(
                  styles.statusPill,
                  statusBadge.statusClass
                )}
              >
                <span className={styles.statusLabel}>{statusBadge.label}</span>
              </div>
            ) : null}

            <Link className={styles.link} style={elementStyle} to={link}>
              <NewspaperPoster
                className={styles.posterImage}
                style={elementStyle}
                images={images}
                size={250}
                lazy={false}
                overflow={true}
                title={title}
              />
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
            detailedProgressBar={overviewOptions.detailedProgressBar}
            isStandalone={false}
          />
        </div>

        <div className={styles.info} style={{ maxHeight: contentHeight }}>
          <div className={styles.titleRow}>
            <Link className={styles.title} to={link}>
              {title}
            </Link>

            <div className={styles.actions}>
              <NewspaperIndexActions
                title={title}
                className={styles.action}
                showSearchAction={overviewOptions.showSearchAction}
                isRefreshingNewspaper={isRefreshingNewspaper}
                isSearchingNewspaper={isSearchingNewspaper}
                onRefreshPress={onRefreshPress}
                onSearchPress={onSearchPress}
                onEditNewspaperPress={onEditNewspaperPress}
              />
            </div>
          </div>

          <Link
            className={styles.synopsis}
            to={link}
            style={{ WebkitLineClamp: synopsisLines }}
          >
            {overview}
          </Link>

          <NewspaperIndexOverviewInfo
            ref={chipStripRef}
            monitored={monitored}
            network={network}
            nextAiring={nextAiring}
            previousAiring={previousAiring}
            added={added}
            seasonCount={seasonCount}
            qualityProfile={qualityProfile}
            sizeOnDisk={sizeOnDisk}
            path={path}
            sortKey={sortKey}
            showNetwork={overviewOptions.showNetwork}
            showMonitored={overviewOptions.showMonitored}
            showQualityProfile={overviewOptions.showQualityProfile}
            showPreviousAiring={overviewOptions.showPreviousAiring}
            showAdded={overviewOptions.showAdded}
            showSeasonCount={overviewOptions.showSeasonCount}
            showPath={overviewOptions.showPath}
            showSizeOnDisk={overviewOptions.showSizeOnDisk}
            showTags={overviewOptions.showTags}
            tags={tags}
          />
        </div>
      </div>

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

export default NewspaperIndexOverview;
