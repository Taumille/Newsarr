import React from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './ImportNewspaperTitle.module.css';

interface ImportNewspaperTitleProps {
  title: string;
  year: number;
  network?: string;
  isExistingNewspaper: boolean;
}

function ImportNewspaperTitle({
  title,
  year,
  network,
  isExistingNewspaper,
}: ImportNewspaperTitleProps) {
  return (
    <div className={styles.titleContainer}>
      <div className={styles.title}>{title}</div>

      {year > 0 && !title.includes(String(year)) ? (
        <span className={styles.year}>({year})</span>
      ) : null}

      {network ? <Label dot={false}>{network}</Label> : null}

      {isExistingNewspaper ? (
        <Label kind={kinds.WARNING}>{translate('Existing')}</Label>
      ) : null}
    </div>
  );
}

export default ImportNewspaperTitle;
