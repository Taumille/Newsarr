import React from 'react';
import { useQueueItemForIssue } from 'Activity/Queue/Details/QueueDetailsProvider';
import QueueDetails from 'Activity/Queue/QueueDetails';
import Icon from 'Components/Icon';
import ProgressBar from 'Components/ProgressBar';
import StatusIndicator from 'Components/StatusIndicator';
import useIssue, { IssueEntity } from 'Issue/useIssue';
import { useIssueFile } from 'IssueFile/IssueFileProvider';
import { icons, kinds, sizes } from 'Helpers/Props';
import isBefore from 'Utilities/Date/isBefore';
import translate from 'Utilities/String/translate';
import IssueQuality from './IssueQuality';
import styles from './IssueStatus.module.css';

interface IssueStatusProps {
  issueId: number;
  issueEntity?: IssueEntity;
  issueFileId: number | undefined;
}

function IssueStatus({
  issueId,
  issueEntity = 'issues',
  issueFileId,
}: IssueStatusProps) {
  const issue = useIssue(issueId, issueEntity);
  const queueItem = useQueueItemForIssue(issueId);
  const issueFile = useIssueFile(issueFileId);

  const { airDateUtc, grabbed, monitored } = issue || {};
  const hasIssueFile = !!issueFile;
  const isQueued = !!queueItem;
  const hasAired = isBefore(airDateUtc);

  if (!issue) {
    return null;
  }

  if (isQueued) {
    const { sizeLeft, size } = queueItem;

    const progress = size ? 100 - (sizeLeft / size) * 100 : 0;

    return (
      <StatusIndicator
        className={styles.center}
        label={translate('IssueIsDownloading')}
      >
        <QueueDetails
          {...queueItem}
          progressBar={
            <ProgressBar
              progress={progress}
              kind={kinds.PURPLE}
              size={sizes.MEDIUM}
            />
          }
        />
      </StatusIndicator>
    );
  }

  if (grabbed) {
    const label = translate('IssueIsDownloading');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.DOWNLOADING} />
      </StatusIndicator>
    );
  }

  if (hasIssueFile) {
    const quality = issueFile.quality;
    const isCutoffNotMet = issueFile.qualityCutoffNotMet;
    const label = translate('IssueDownloaded');

    return (
      <StatusIndicator className={styles.center} label={label}>
        <IssueQuality
          quality={quality}
          size={issueFile.size}
          isCutoffNotMet={isCutoffNotMet}
          title={label}
        />
      </StatusIndicator>
    );
  }

  if (!airDateUtc) {
    const label = translate('Tba');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.TBA} />
      </StatusIndicator>
    );
  }

  if (!monitored) {
    const label = translate('IssueIsNotMonitored');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.MONITORED} kind={kinds.DISABLED} />
      </StatusIndicator>
    );
  }

  if (hasAired) {
    const label = translate('IssueMissingFromDisk');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.MISSING} />
      </StatusIndicator>
    );
  }

  const label = translate('IssueHasNotAired');

  return (
    <StatusIndicator className={styles.center} label={label} title={label}>
      <Icon name={icons.NOT_AIRED} />
    </StatusIndicator>
  );
}

export default IssueStatus;
