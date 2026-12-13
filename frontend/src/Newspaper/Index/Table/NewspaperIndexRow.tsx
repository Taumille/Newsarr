import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import CheckInput from 'Components/Form/CheckInput';
import HeartRating from 'Components/HeartRating';
import Link from 'Components/Link/Link';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import VirtualTableSelectCell from 'Components/Table/Cells/VirtualTableSelectCell';
import Column from 'Components/Table/Column';
import getReleaseTypeName from 'Issue/getReleaseTypeName';
import useCountryName from 'Internationalization/useCountryName';
import DeleteNewspaperModal from 'Newspaper/Delete/DeleteNewspaperModal';
import EditNewspaperModal from 'Newspaper/Edit/EditNewspaperModal';
import { Statistics } from 'Newspaper/Newspaper';
import NewspaperBanner from 'Newspaper/NewspaperBanner';
import NewspaperMovePending from 'Newspaper/NewspaperMovePending';
import { useNewspaperTableOptions } from 'Newspaper/newspaperOptionsStore';
import NewspaperTitleLink from 'Newspaper/NewspaperTitleLink';
import { SelectStateInputProps } from 'typings/props';
import formatBytes from 'Utilities/Number/formatBytes';
import getNewspaperPath from 'Utilities/Newspaper/getNewspaperPath';
import titleCase from 'Utilities/String/titleCase';
import translate from 'Utilities/String/translate';
import NewspaperIndexProgressBar from '../ProgressBar/NewspaperIndexProgressBar';
import NewspaperIndexActions from '../NewspaperIndexActions';
import useNewspaperIndexItem from '../useNewspaperIndexItem';
import hasGrowableColumns from './hasGrowableColumns';
import SeasonsCell from './SeasonsCell';
import NewspaperStatusCell from './NewspaperStatusCell';
import TagsCell from './TagsCell';
import styles from './NewspaperIndexRow.module.css';

interface NewspaperIndexRowProps {
  newspaperId: number;
  sortKey: string;
  columns: Column[];
  isSelectMode: boolean;
}

function NewspaperIndexRow(props: NewspaperIndexRowProps) {
  const { newspaperId, columns, isSelectMode } = props;

  const {
    newspaper,
    qualityProfile,
    latestSeason,
    isRefreshingNewspaper,
    isSearchingNewspaper,
  } = useNewspaperIndexItem(newspaperId);

  const { showBanners, showSearchAction } = useNewspaperTableOptions();

  const executeCommand = useExecuteCommand();
  const [hasBannerError, setHasBannerError] = useState(false);
  const [isEditNewspaperModalOpen, setIsEditNewspaperModalOpen] = useState(false);
  const [isDeleteNewspaperModalOpen, setIsDeleteNewspaperModalOpen] = useState(false);
  const { getIsSelected, toggleSelected } = useSelect();
  const originalCountryName = useCountryName(newspaper?.originalCountry);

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

  const onBannerLoadError = useCallback(() => {
    setHasBannerError(true);
  }, [setHasBannerError]);

  const onBannerLoad = useCallback(() => {
    setHasBannerError(false);
  }, [setHasBannerError]);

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

  const checkInputCallback = useCallback(() => {
    // Mock handler to satisfy `onChange` being required for `CheckInput`.
  }, []);

  const onSelectedChange = useCallback(
    ({ id, value, shiftKey }: SelectStateInputProps) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [toggleSelected]
  );

  const nextAiring = newspaper?.nextAiring;

  if (!newspaper) {
    return null;
  }

  const {
    title,
    monitored,
    monitorNewItems,
    status,
    path,
    titleSlug,
    pendingPath,
    previousAiring,
    added,
    statistics = {} as Statistics,
    seasonFolder,
    images,
    newspaperType,
    network,
    originalLanguage,
    certification,
    year,
    useSceneNumbering,
    language,
    seasonType,
    seasonTypes,
    genres = [],
    ratings,
    seasons = [],
    tags = [],
  } = newspaper;

  const {
    seasonCount = 0,
    issueCount = 0,
    issueFileCount = 0,
    totalIssueCount = 0,
    sizeOnDisk = 0,
    releaseGroups = [],
    releaseTypes = [],
    issueFileQualities = [],
  } = statistics;

  return (
    <>
      {isSelectMode ? (
        <VirtualTableSelectCell
          id={newspaperId}
          isSelected={getIsSelected(newspaperId)}
          isDisabled={false}
          onSelectedChange={onSelectedChange}
        />
      ) : null}

      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'status') {
          return (
            <NewspaperStatusCell
              key={name}
              className={styles[name]}
              newspaperId={newspaperId}
              monitored={monitored}
              status={status}
              isSelectMode={isSelectMode}
              component={VirtualTableRowCell}
            />
          );
        }

        if (name === 'sortTitle') {
          return (
            <VirtualTableRowCell
              key={name}
              className={classNames(
                styles[name],
                showBanners && styles.banner,
                showBanners && !hasGrowableColumns(columns) && styles.bannerGrow
              )}
            >
              {showBanners ? (
                <Link
                  className={styles.link}
                  to={getNewspaperPath({ id: newspaperId, titleSlug })}
                >
                  <NewspaperBanner
                    className={styles.bannerImage}
                    images={images}
                    lazy={false}
                    overflow={true}
                    title={title}
                    onError={onBannerLoadError}
                    onLoad={onBannerLoad}
                  />

                  {hasBannerError ? (
                    <div className={styles.overlayTitle}>{title}</div>
                  ) : null}
                </Link>
              ) : (
                <NewspaperTitleLink
                  newspaperId={newspaperId}
                  titleSlug={titleSlug}
                  title={title}
                />
              )}
            </VirtualTableRowCell>
          );
        }

        if (name === 'newspaperType') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {titleCase(newspaperType)}
            </VirtualTableRowCell>
          );
        }

        if (name === 'network') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {network}
            </VirtualTableRowCell>
          );
        }

        if (name === 'originalCountry') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {originalCountryName}
            </VirtualTableRowCell>
          );
        }

        if (name === 'originalLanguage') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {originalLanguage.name}
            </VirtualTableRowCell>
          );
        }

        if (name === 'qualityProfileId') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span className={styles.qualityChip}>
                {qualityProfile?.name ?? ''}
              </span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'nextAiring') {
          if (!nextAiring) {
            return (
              <VirtualTableRowCell key={name} className={styles[name]}>
                <span className={styles.nextAiringEmpty}>—</span>
              </VirtualTableRowCell>
            );
          }

          return (
            // eslint-disable-next-line @typescript-eslint/ban-ts-comment
            // @ts-ignore ts(2739)
            <RelativeDateCell
              key={name}
              className={styles[name]}
              date={nextAiring}
              component={VirtualTableRowCell}
            />
          );
        }

        if (name === 'previousAiring') {
          return (
            // eslint-disable-next-line @typescript-eslint/ban-ts-comment
            // @ts-ignore ts(2739)
            <RelativeDateCell
              key={name}
              className={styles[name]}
              date={previousAiring}
              component={VirtualTableRowCell}
            />
          );
        }

        if (name === 'added') {
          return (
            // eslint-disable-next-line @typescript-eslint/ban-ts-comment
            // @ts-ignore ts(2739)
            <RelativeDateCell
              key={name}
              className={styles[name]}
              date={added}
              component={VirtualTableRowCell}
            />
          );
        }

        if (name === 'seasonCount') {
          return (
            <SeasonsCell
              key={name}
              className={styles[name]}
              newspaperId={newspaperId}
              seasonCount={seasonCount}
              seasons={seasons}
              isSelectMode={isSelectMode}
            />
          );
        }

        if (name === 'seasonFolder') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <CheckInput
                name="seasonFolder"
                value={seasonFolder}
                isDisabled={true}
                onChange={checkInputCallback}
              />
            </VirtualTableRowCell>
          );
        }

        if (name === 'issueProgress') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <NewspaperIndexProgressBar
                newspaperId={newspaperId}
                monitored={monitored}
                status={status}
                issueCount={issueCount}
                issueFileCount={issueFileCount}
                totalIssueCount={totalIssueCount}
                width={125}
                detailedProgressBar={true}
                isStandalone={true}
              />
            </VirtualTableRowCell>
          );
        }

        if (name === 'latestSeason') {
          if (!latestSeason) {
            return <VirtualTableRowCell key={name} className={styles[name]} />;
          }

          const seasonStatistics = latestSeason.statistics || {};

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <NewspaperIndexProgressBar
                newspaperId={newspaperId}
                seasonNumber={latestSeason.seasonNumber}
                monitored={monitored}
                status={status}
                issueCount={seasonStatistics.issueCount}
                issueFileCount={seasonStatistics.issueFileCount}
                totalIssueCount={seasonStatistics.totalIssueCount}
                width={125}
                detailedProgressBar={true}
                isStandalone={true}
              />
            </VirtualTableRowCell>
          );
        }

        if (name === 'issueCount') {
          const isComplete =
            totalIssueCount > 0 && issueFileCount >= totalIssueCount;
          const fillPercent =
            totalIssueCount > 0
              ? Math.min(100, (issueFileCount / totalIssueCount) * 100)
              : 0;

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span>
                {issueFileCount} / {totalIssueCount}
              </span>
              <div className={styles.issueBar}>
                <div
                  className={classNames(
                    styles.issueBarFill,
                    isComplete && styles.issueBarFillComplete
                  )}
                  style={{ width: `${fillPercent}%` }}
                />
              </div>
            </VirtualTableRowCell>
          );
        }

        if (name === 'year') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {year}
            </VirtualTableRowCell>
          );
        }

        if (name === 'path') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {path}

              {pendingPath ? (
                <NewspaperMovePending
                  className={styles.movePendingIcon}
                  pendingPath={pendingPath}
                />
              ) : null}
            </VirtualTableRowCell>
          );
        }

        if (name === 'sizeOnDisk') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {formatBytes(sizeOnDisk)}
            </VirtualTableRowCell>
          );
        }

        if (name === 'averageSizePerIssue') {
          const averageSize =
            issueFileCount > 0 ? sizeOnDisk / issueFileCount : 0;

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {averageSize ? formatBytes(averageSize) : null}
            </VirtualTableRowCell>
          );
        }

        if (name === 'genres') {
          const joinedGenres = genres.join(', ');

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span title={joinedGenres}>{joinedGenres}</span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'ratings') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <HeartRating rating={ratings.value} votes={ratings.votes} />
            </VirtualTableRowCell>
          );
        }

        if (name === 'certification') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {certification}
            </VirtualTableRowCell>
          );
        }

        if (name === 'releaseGroups') {
          const joinedReleaseGroups = releaseGroups.join(', ');
          const truncatedReleaseGroups =
            releaseGroups.length > 3
              ? `${releaseGroups.slice(0, 3).join(', ')}...`
              : joinedReleaseGroups;

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span title={joinedReleaseGroups}>{truncatedReleaseGroups}</span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'releaseTypes') {
          const joinedReleaseTypes = releaseTypes
            .map(getReleaseTypeName)
            .join(', ');
          const truncatedReleaseTypes =
            releaseTypes.length > 3
              ? `${releaseTypes
                  .slice(0, 3)
                  .map(getReleaseTypeName)
                  .join(', ')}...`
              : joinedReleaseTypes;

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span title={joinedReleaseTypes}>{truncatedReleaseTypes}</span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'issueFileQualities') {
          const joinedQualities = issueFileQualities
            .map((q) => q.name)
            .join(', ');
          const truncatedQualities =
            issueFileQualities.length > 3
              ? `${issueFileQualities
                  .slice(0, 3)
                  .map((q) => q.name)
                  .join(', ')}...`
              : joinedQualities;

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span title={joinedQualities}>{truncatedQualities}</span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'tags') {
          return <TagsCell key={name} className={styles[name]} tags={tags} />;
        }

        if (name === 'useSceneNumbering') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <CheckInput
                className={styles.checkInput}
                name="useSceneNumbering"
                value={useSceneNumbering}
                isDisabled={true}
                onChange={checkInputCallback}
              />
            </VirtualTableRowCell>
          );
        }

        if (name === 'monitorNewItems') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {monitorNewItems === 'all'
                ? translate('SeasonsMonitoredAll')
                : translate('SeasonsMonitoredNone')}
            </VirtualTableRowCell>
          );
        }

        if (name === 'language') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {language.name}
            </VirtualTableRowCell>
          );
        }

        if (name === 'seasonType') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {seasonTypes.find((s) => s.type === seasonType)?.name ??
                seasonType}
            </VirtualTableRowCell>
          );
        }

        if (name === 'actions') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <NewspaperIndexActions
                title={title}
                showSearchAction={showSearchAction}
                isRefreshingNewspaper={isRefreshingNewspaper}
                isSearchingNewspaper={isSearchingNewspaper}
                onRefreshPress={onRefreshPress}
                onSearchPress={onSearchPress}
                onEditNewspaperPress={onEditNewspaperPress}
              />
            </VirtualTableRowCell>
          );
        }

        return null;
      })}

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
    </>
  );
}

export default NewspaperIndexRow;
