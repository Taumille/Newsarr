import React from 'react';
import { useQueueDetailsForNewspaper } from 'Activity/Queue/Details/QueueDetailsProvider';
import Label from 'Components/Label';
import { icons, kinds, sizes } from 'Helpers/Props';
import { Kind } from 'Helpers/Props/kinds';

function getIssueCountKind(
  monitored: boolean,
  issueFileCount: number,
  issueCount: number,
  isDownloading: boolean
) {
  if (isDownloading) {
    return kinds.PURPLE;
  }

  if (issueFileCount === issueCount && issueCount > 0) {
    return kinds.SUCCESS;
  }

  if (!monitored) {
    return kinds.WARNING;
  }

  if (issueCount === 0) {
    return kinds.DEFAULT;
  }

  return kinds.DANGER;
}

function getIssueCountIcon(kind: Kind) {
  switch (kind) {
    case kinds.PURPLE:
      return icons.DOWNLOADING;
    case kinds.SUCCESS:
      return icons.CHECK;
    case kinds.WARNING:
      return icons.UNMONITORED;
    case kinds.DEFAULT:
      return icons.NOT_AIRED;
    default:
      return icons.MISSING;
  }
}

interface SeasonProgressLabelProps {
  className: string;
  newspaperId: number;
  seasonNumber: number;
  monitored: boolean;
  issueCount: number;
  issueFileCount: number;
}

function SeasonProgressLabel({
  className,
  newspaperId,
  seasonNumber,
  monitored,
  issueCount,
  issueFileCount,
}: SeasonProgressLabelProps) {
  const queueDetails = useQueueDetailsForNewspaper(newspaperId, seasonNumber);

  const newDownloads = queueDetails.count - queueDetails.issuesWithFiles;
  const text = newDownloads
    ? `${issueFileCount} + ${newDownloads} / ${issueCount}`
    : `${issueFileCount} / ${issueCount}`;

  const kind = getIssueCountKind(
    monitored,
    issueFileCount,
    issueCount,
    queueDetails.count > 0
  );

  return (
    <Label
      className={className}
      kind={kind}
      size={sizes.LARGE}
      icon={getIssueCountIcon(kind)}
    >
      <span>{text}</span>
    </Label>
  );
}

export default SeasonProgressLabel;
