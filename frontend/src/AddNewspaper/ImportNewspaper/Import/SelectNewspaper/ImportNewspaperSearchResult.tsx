import classNames from 'classnames';
import React, { useCallback, useEffect, useRef } from 'react';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import useExistingNewspaper from 'Newspaper/useExistingNewspaper';
import translate from 'Utilities/String/translate';
import ImportNewspaperTitle from './ImportNewspaperTitle';
import styles from './ImportNewspaperSearchResult.module.css';

interface ImportNewspaperSearchResultProps {
  id: string;
  tvdbId: number;
  title: string;
  year: number;
  network?: string;
  isHighlighted: boolean;
  onPress: (tvdbId: number) => void;
}

function ImportNewspaperSearchResult({
  id,
  tvdbId,
  title,
  year,
  network,
  isHighlighted,
  onPress,
}: ImportNewspaperSearchResultProps) {
  const existingNewspaper = useExistingNewspaper(tvdbId);

  const rowRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (isHighlighted) {
      rowRef.current?.scrollIntoView({ block: 'nearest' });
    }
  }, [isHighlighted]);

  const handlePress = useCallback(() => {
    onPress(tvdbId);
  }, [tvdbId, onPress]);

  return (
    <div
      ref={rowRef}
      className={classNames(
        styles.container,
        isHighlighted ? styles.highlighted : undefined
      )}
      role="row"
      id={id}
      aria-selected={isHighlighted}
    >
      <div className={styles.newspaperCell} role="gridcell">
        <Link className={styles.newspaper} onPress={handlePress}>
          <ImportNewspaperTitle
            title={title}
            year={year}
            network={network}
            isExistingNewspaper={!!existingNewspaper}
          />
        </Link>
      </div>

      <div className={styles.tvdbLinkCell} role="gridcell">
        <IconButton
          className={styles.tvdbLink}
          iconClassName={styles.tvdbLinkIcon}
          name={icons.EXTERNAL_LINK}
          size={16}
          to={`https://www.thetvdb.com/?tab=newspaper&id=${tvdbId}`}
          title={translate('ViewNewspaperOnTvdb', { title })}
          aria-label={translate('ViewNewspaperOnTvdb', { title })}
        />
      </div>
    </div>
  );
}

export default ImportNewspaperSearchResult;
