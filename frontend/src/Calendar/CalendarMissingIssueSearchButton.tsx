import moment from 'moment-timezone';
import React, { useCallback } from 'react';
import { useQueueDetails } from 'Activity/Queue/Details/QueueDetailsProvider';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import PageToolbarButton from 'Components/Page/Toolbar/PageToolbarButton';
import { icons } from 'Helpers/Props';
import isBefore from 'Utilities/Date/isBefore';
import translate from 'Utilities/String/translate';
import useCalendar, {
  setCalendarSearchMissingIssueIds,
  useCalendarRange,
  useCalendarSearchMissingIssueIds,
} from './useCalendar';

const useMissingIssueIdsSelector = () => {
  const { start, end } = useCalendarRange();
  const { data } = useCalendar();
  const queueDetails = useQueueDetails();

  return data.reduce<number[]>((acc, issue) => {
    const airDateUtc = issue.airDateUtc;

    if (
      !issue.issueFileId &&
      moment(airDateUtc).isAfter(start) &&
      moment(airDateUtc).isBefore(end) &&
      isBefore(issue.airDateUtc) &&
      !queueDetails.some((details) => details.issueIds?.includes(issue.id))
    ) {
      acc.push(issue.id);
    }

    return acc;
  }, []);
};

export default function CalendarMissingIssueSearchButton() {
  const executeCommand = useExecuteCommand();
  const searchMissingIssueIds = useCalendarSearchMissingIssueIds();
  const missingIssueIds = useMissingIssueIdsSelector();

  const isSearchingIssues = useCommandExecuting(CommandNames.IssueSearch, {
    issueIds: searchMissingIssueIds,
  });

  const isSearchingForMissing =
    !!searchMissingIssueIds && isSearchingIssues;

  const handlePress = useCallback(() => {
    setCalendarSearchMissingIssueIds(missingIssueIds);

    executeCommand({
      name: CommandNames.IssueSearch,
      issueIds: missingIssueIds,
    });
  }, [missingIssueIds, executeCommand]);

  return (
    <PageToolbarButton
      label={translate('SearchForMissing')}
      iconName={icons.SEARCH}
      isDisabled={!missingIssueIds.length}
      isSpinning={isSearchingForMissing}
      onPress={handlePress}
    />
  );
}
