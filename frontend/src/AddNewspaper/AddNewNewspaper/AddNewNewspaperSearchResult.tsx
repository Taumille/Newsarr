import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import AddNewspaper from 'AddNewspaper/AddNewspaper';
import { useAppDimension } from 'App/appStore';
import HeartRating from 'Components/HeartRating';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import MetadataAttribution from 'Components/MetadataAttribution';
import { icons } from 'Helpers/Props';
import { useLanguageById } from 'Language/useLanguages';
import { Statistics } from 'Newspaper/Newspaper';
import NewspaperGenres from 'Newspaper/NewspaperGenres';
import NewspaperPoster from 'Newspaper/NewspaperPoster';
import useExistingNewspaper from 'Newspaper/useExistingNewspaper';
import { useMetadataSourceSettingsValues } from 'Settings/MetadataSource/useMetadataSourceSettings';
import getNewspaperPath from 'Utilities/Newspaper/getNewspaperPath';
import translate from 'Utilities/String/translate';
import AddNewNewspaperModal from './AddNewNewspaperModal';
import styles from './AddNewNewspaperSearchResult.module.css';

function getStatusChip(status: string) {
  switch (status) {
    case 'continuing':
      return { dot: styles.chipDotAiring, label: translate('Continuing') };
    case 'upcoming':
      return { dot: styles.chipDotUpcoming, label: translate('Upcoming') };
    case 'ended':
      return { dot: styles.chipDotEnded, label: translate('Ended') };
    case 'deleted':
      return { dot: styles.chipDotFinished, label: translate('Deleted') };
    default:
      return null;
  }
}

interface AddNewNewspaperSearchResultProps {
  newspaper: AddNewspaper;
}

function AddNewNewspaperSearchResult({ newspaper }: AddNewNewspaperSearchResultProps) {
  const {
    tvdbId,
    title: lookupTitle,
    originalTitle,
    year,
    network,
    originalLanguage,
    genres = [],
    status,
    statistics = {} as Statistics,
    ratings,
    overview: lookupOverview,
    newspaperType,
    translations,
    images,
    isExcluded,
  } = newspaper;

  const { preferredMetadataLanguage } = useMetadataSourceSettingsValues();
  const language = useLanguageById(preferredMetadataLanguage);
  const existingNewspaper = useExistingNewspaper(tvdbId);
  const isSmallScreen = useAppDimension('isSmallScreen');
  const [isNewAddNewspaperModalOpen, setIsNewAddNewspaperModalOpen] = useState(false);

  const seasonCount = statistics.seasonCount;
  const translation = translations.find((t) => t.language.id === language?.id);
  const title = translation?.title ?? originalTitle ?? lookupTitle;
  const overview = translation?.overview ?? lookupOverview;

  const handlePress = useCallback(() => {
    setIsNewAddNewspaperModalOpen(true);
  }, []);

  const handleAddNewspaperModalClose = useCallback(() => {
    setIsNewAddNewspaperModalOpen(false);
  }, []);

  const handleTvdbLinkPress = useCallback((event: React.SyntheticEvent) => {
    event.stopPropagation();
  }, []);

  const linkProps = existingNewspaper
    ? { to: getNewspaperPath(existingNewspaper) }
    : { onPress: handlePress };
  let seasons = translate('OneSeason');

  if (seasonCount > 1) {
    seasons = translate('CountSeasons', { count: seasonCount });
  }

  const statusChip = getStatusChip(status);

  return (
    <div
      className={classNames(
        styles.searchResult,
        isExcluded && styles.searchResultExcluded
      )}
    >
      <Link
        className={styles.underlay}
        aria-label={
          existingNewspaper ? title : translate('AddNewspaperWithTitle', { title })
        }
        {...linkProps}
      />

      <div className={styles.overlay}>
        {isSmallScreen ? null : (
          <NewspaperPoster
            className={styles.poster}
            images={images}
            size={250}
            overflow={true}
            lazy={false}
            title={title}
          />
        )}

        <div className={styles.content}>
          <div className={styles.titleRow}>
            <div className={styles.titleContainer}>
              <div className={styles.title}>
                {title}

                {!title.includes(String(year)) && year ? (
                  <span className={styles.year}>({year})</span>
                ) : null}
              </div>
            </div>

            <div className={styles.icons}>
              {existingNewspaper ? (
                <Icon
                  className={styles.alreadyExistsIcon}
                  name={icons.CHECK_CIRCLE}
                  size={24}
                  title={translate('AlreadyInYourLibrary')}
                />
              ) : null}

              {isExcluded ? (
                <Icon
                  className={styles.excludedIcon}
                  name={icons.DANGER}
                  size={24}
                  title={translate('NewspaperInImportListExclusions')}
                />
              ) : null}

              <Link
                className={styles.tvdbLink}
                to={`https://www.thetvdb.com/?tab=newspaper&id=${tvdbId}`}
                aria-label={translate('ViewNewspaperOnTvdb', { title })}
                onPress={handleTvdbLinkPress}
              >
                <Icon name={icons.EXTERNAL_LINK} size={16} aria-hidden={true} />
              </Link>
            </div>
          </div>

          <div className={styles.chips}>
            {ratings.votes > 0 ? (
              <span className={styles.chip}>
                <HeartRating
                  rating={ratings.value}
                  votes={ratings.votes}
                  iconSize={11}
                />
              </span>
            ) : null}

            {statusChip ? (
              <span className={styles.chip}>
                <span className={classNames(styles.chipDot, statusChip.dot)} />
                {statusChip.label}
              </span>
            ) : null}

            {network ? <span className={styles.chip}>{network}</span> : null}

            {originalLanguage?.name ? (
              <span className={styles.chip}>{originalLanguage.name}</span>
            ) : null}

            {genres.length > 0 ? (
              <span className={styles.chip}>
                <NewspaperGenres className={styles.genres} genres={genres} />
              </span>
            ) : null}

            {seasonCount ? (
              <span className={styles.chip}>{seasons}</span>
            ) : null}
          </div>

          <div className={styles.overview}>{overview}</div>

          <MetadataAttribution />
        </div>
      </div>

      <AddNewNewspaperModal
        isOpen={isNewAddNewspaperModalOpen && !existingNewspaper}
        newspaper={newspaper}
        initialNewspaperType={newspaperType}
        onModalClose={handleAddNewspaperModalClose}
      />
    </div>
  );
}

export default AddNewNewspaperSearchResult;
