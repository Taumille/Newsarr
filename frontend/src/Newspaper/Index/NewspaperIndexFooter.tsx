import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import { useNewspaperIndex } from 'Newspaper/useNewspaper';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './NewspaperIndexFooter.module.css';

export default function NewspaperIndexFooter() {
  const { data: newspaper } = useNewspaperIndex();
  const count = newspaper.length;
  let issues = 0;
  let issueFiles = 0;
  let ended = 0;
  let continuing = 0;
  let monitored = 0;
  let totalFileSize = 0;

  newspaper.forEach((s) => {
    const {
      statistics = { issueCount: 0, issueFileCount: 0, sizeOnDisk: 0 },
    } = s;

    const {
      issueCount = 0,
      issueFileCount = 0,
      sizeOnDisk = 0,
    } = statistics;

    issues += issueCount;
    issueFiles += issueFileCount;

    if (s.status === 'ended') {
      ended++;
    } else {
      continuing++;
    }

    if (s.monitored) {
      monitored++;
    }

    totalFileSize += sizeOnDisk;
  });

  return (
    <div className={styles.footer}>
      <div>
        <div className={styles.legendItem}>
          <div className={styles.continuing} />
          <div>{translate('NewspaperIndexFooterContinuing')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.ended} />
          <div>{translate('NewspaperIndexFooterEnded')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.missingMonitored} />
          <div>{translate('NewspaperIndexFooterMissingMonitored')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.missingUnmonitored} />
          <div>{translate('NewspaperIndexFooterMissingUnmonitored')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.downloading} />
          <div>{translate('NewspaperIndexFooterDownloading')}</div>
        </div>
      </div>

      <div className={styles.statistics}>
        <DescriptionList>
          <DescriptionListItem title={translate('Newspaper')} data={count} />

          <DescriptionListItem title={translate('Ended')} data={ended} />

          <DescriptionListItem
            title={translate('Continuing')}
            data={continuing}
          />
        </DescriptionList>

        <DescriptionList>
          <DescriptionListItem
            title={translate('Monitored')}
            data={monitored}
          />

          <DescriptionListItem
            title={translate('Unmonitored')}
            data={count - monitored}
          />
        </DescriptionList>

        <DescriptionList>
          <DescriptionListItem title={translate('Issues')} data={issues} />

          <DescriptionListItem title={translate('Files')} data={issueFiles} />
        </DescriptionList>

        <DescriptionList>
          <DescriptionListItem
            title={translate('TotalFileSize')}
            data={formatBytes(totalFileSize)}
          />
        </DescriptionList>
      </div>
    </div>
  );
}
