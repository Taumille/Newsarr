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

  return kinds.DANGER;
}

function getIssueCountIcon(kind: Kind, issueCount: number) {
  switch (kind) {
    case kinds.PURPLE:
      return icons.DOWNLOADING;
    case kinds.SUCCESS:
      return icons.CHECK;
    case kinds.WARNING:
      return icons.UNMONITORED;
    default:
      return issueCount === 0 ? icons.NOT_AIRED : icons.MISSING;
  }
}

interface NewspaperProgressLabelProps {
  className: string;
  newspaperId: number;
  monitored: boolean;
  issueCount: number;
  issueFileCount: number;
}

function NewspaperProgressLabel({
  className,
  newspaperId,
  monitored,
  issueCount,
  issueFileCount,
}: NewspaperProgressLabelProps) {
  const queueDetails = useQueueDetailsForNewspaper(newspaperId);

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
      icon={getIssueCountIcon(kind, issueCount)}
    >
      <span>{text}</span>
    </Label>
  );
}

export default NewspaperProgressLabel;
