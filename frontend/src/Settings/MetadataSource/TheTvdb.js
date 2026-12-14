import React from 'react';
import InlineMarkdown from 'Components/Markdown/InlineMarkdown';
import translate from 'Utilities/String/translate';
import styles from './TheTvdb.css';

function TheTvdb(props) {
  return (
    <div className={styles.container}>
      <div className={styles.info}>
        <div className={styles.title}>
          {translate('TheTvdb')}
        </div>
        <InlineMarkdown data={translate('SeriesAndEpisodeInformationIsProvidedByTheTVDB', { url: 'https://donate.wikimedia.org/' })} />
      </div>

    </div>
  );
}

export default TheTvdb;
