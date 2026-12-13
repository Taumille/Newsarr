import React, { useMemo } from 'react';
import { useQueueDetailsForNewspaper } from 'Activity/Queue/Details/QueueDetailsProvider';
import ProgressBar from 'Components/ProgressBar';
import { sizes } from 'Helpers/Props';
import { NewspaperStatus } from 'Newspaper/Newspaper';
import getProgressBarKind from 'Utilities/Newspaper/getProgressBarKind';
import translate from 'Utilities/String/translate';
import styles from './NewspaperIndexProgressBar.module.css';

interface NewspaperIndexProgressBarProps {
  newspaperId: number;
  seasonNumber?: number;
  monitored: boolean;
  status: NewspaperStatus;
  issueCount: number;
  issueFileCount: number;
  totalIssueCount: number;
  width: number;
  detailedProgressBar: boolean;
  isStandalone: boolean;
}

function NewspaperIndexProgressBar(props: NewspaperIndexProgressBarProps) {
  const {
    newspaperId,
    seasonNumber,
    monitored,
    status,
    issueCount,
    issueFileCount,
    totalIssueCount,
    width,
    detailedProgressBar,
    isStandalone,
  } = props;

  const queueDetails = useQueueDetailsForNewspaper(newspaperId, seasonNumber);

  const containerClassName = useMemo(() => {
    if (isStandalone) {
      return undefined;
    }

    if (detailedProgressBar) {
      return styles.progressDetailed;
    }

    return styles.progress;
  }, [isStandalone, detailedProgressBar]);

  const newDownloads = queueDetails.count - queueDetails.issuesWithFiles;
  const progress = issueCount ? (issueFileCount / issueCount) * 100 : 100;
  const text = newDownloads
    ? `${issueFileCount} + ${newDownloads} / ${issueCount}`
    : `${issueFileCount} / ${issueCount}`;

  return (
    <ProgressBar
      className={
        detailedProgressBar ? styles.progressBarDetailed : styles.progressBar
      }
      containerClassName={containerClassName}
      progress={progress}
      kind={getProgressBarKind(
        status,
        monitored,
        progress,
        queueDetails.count > 0
      )}
      size={detailedProgressBar ? sizes.MEDIUM : sizes.SMALL}
      showText={detailedProgressBar}
      text={text}
      title={translate('NewspaperProgressBarText', {
        issueFileCount,
        issueCount,
        totalIssueCount,
        downloadingCount: queueDetails.count,
      })}
      width={width}
    />
  );
}

export default NewspaperIndexProgressBar;
