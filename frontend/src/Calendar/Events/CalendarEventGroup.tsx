import classNames from 'classnames';
import moment from 'moment-timezone';
import React, {
  useCallback,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
} from 'react';
import { useIsDownloadingIssues } from 'Activity/Queue/Details/QueueDetailsProvider';
import { useCalendarOptions } from 'Calendar/calendarOptionsStore';
import getStatusStyle from 'Calendar/getStatusStyle';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import getFinaleTypeName from 'Issue/getFinaleTypeName';
import { icons, kinds } from 'Helpers/Props';
import { useSingleNewspaper } from 'Newspaper/useNewspaper';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import { CalendarItem } from 'typings/Calendar';
import formatTime from 'Utilities/Date/formatTime';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import CalendarEvent from './CalendarEvent';
import getCalendarStatusLabel from './getCalendarStatusLabel';
import styles from './CalendarEventGroup.module.css';

interface CalendarEventGroupProps {
  issueIds: number[];
  newspaperId: number;
  events: CalendarItem[];
  onEventModalOpenToggle: (isOpen: boolean) => void;
}

function CalendarEventGroup({
  issueIds,
  newspaperId,
  events,
  onEventModalOpenToggle,
}: CalendarEventGroupProps) {
  const isDownloading = useIsDownloadingIssues(issueIds);
  const newspaper = useSingleNewspaper(newspaperId)!;

  const { timeFormat } = useUiSettingsValues();

  const { showIssueInformation, showFinaleIcon, fullColorEvents } =
    useCalendarOptions();

  const [isExpanded, setIsExpanded] = useState(false);
  const expandedContentId = useId();
  const toggleButtonId = useId();
  const restoreToggleFocus = useRef(false);

  const firstIssue = events[0];
  const lastIssue = events[events.length - 1];
  const airDateUtc = firstIssue.airDateUtc;
  const startTime = moment(airDateUtc);
  const endTime = moment(lastIssue.airDateUtc).add(newspaper.runtime, 'minutes');
  const seasonNumber = firstIssue.seasonNumber;

  const { allDownloaded, anyGrabbed, anyMonitored, allAbsoluteIssueNumbers } =
    useMemo(() => {
      let files = 0;
      let grabbed = 0;
      let monitored = 0;
      let absoluteIssueNumbers = 0;

      events.forEach((event) => {
        if (event.issueFileId) {
          files++;
        }

        if (event.grabbed) {
          grabbed++;
        }

        if (newspaper.monitored && event.monitored) {
          monitored++;
        }

        if (event.absoluteIssueNumber) {
          absoluteIssueNumbers++;
        }
      });

      return {
        allDownloaded: files === events.length,
        anyGrabbed: grabbed > 0,
        anyMonitored: monitored > 0,
        allAbsoluteIssueNumbers: absoluteIssueNumbers === events.length,
      };
    }, [newspaper, events]);

  const anyDownloading = isDownloading || anyGrabbed;

  const statusStyle = getStatusStyle(
    allDownloaded,
    anyDownloading,
    startTime,
    endTime,
    anyMonitored
  );
  const isMissingAbsoluteNumber =
    newspaper.newspaperType === 'anime' &&
    seasonNumber > 0 &&
    !allAbsoluteIssueNumbers;
  const expandLabel = translate('CalendarExpandIssueGroup', {
    count: events.length,
    newspaper: newspaper.title,
    season: seasonNumber,
    status: getCalendarStatusLabel(statusStyle),
  });
  const collapseLabel = translate('CalendarCollapseIssueGroup', {
    newspaper: newspaper.title,
    season: seasonNumber,
  });

  const handleExpandPress = useCallback(() => {
    restoreToggleFocus.current = true;
    setIsExpanded((state) => !state);
  }, []);

  useEffect(() => {
    if (restoreToggleFocus.current) {
      document.getElementById(toggleButtonId)?.focus();
      restoreToggleFocus.current = false;
    }
  }, [isExpanded, toggleButtonId]);

  if (isExpanded) {
    return (
      <div>
        <div id={expandedContentId}>
          <ul className={styles.expandedEventList}>
            {events.map((event) => {
              return (
                <li key={event.id}>
                  <CalendarEvent
                    issueId={event.id}
                    {...event}
                    onEventModalOpenToggle={onEventModalOpenToggle}
                  />
                </li>
              );
            })}
          </ul>
        </div>

        <Link
          id={toggleButtonId}
          className={styles.collapseContainer}
          aria-label={collapseLabel}
          aria-expanded={true}
          aria-controls={expandedContentId}
          onPress={handleExpandPress}
        >
          <Icon name={icons.COLLAPSE} aria-hidden={true} />
        </Link>
      </div>
    );
  }

  return (
    <div
      className={classNames(
        styles.eventGroup,
        styles[statusStyle],
        fullColorEvents && 'fullColor'
      )}
    >
      <div id={expandedContentId} hidden={true} />

      <div className={styles.info}>
        <div className={styles.newspaperTitle}>{newspaper.title}</div>

        <div
          className={classNames(
            styles.statusContainer,
            fullColorEvents && 'fullColor'
          )}
        >
          {isMissingAbsoluteNumber ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={icons.WARNING}
              kind={kinds.WARNING}
              title={translate('IssueMissingAbsoluteNumber')}
            />
          ) : null}

          {anyDownloading ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={icons.DOWNLOADING}
              title={translate('AnIssueIsDownloading')}
            />
          ) : null}

          {firstIssue.issueNumber === 1 && seasonNumber > 0 ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={icons.PREMIERE}
              kind={kinds.INFO}
              title={
                seasonNumber === 1
                  ? translate('NewspaperPremiere')
                  : translate('SeasonPremiere')
              }
            />
          ) : null}

          {showFinaleIcon && lastIssue.finaleType ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={
                lastIssue.finaleType === 'newspaper'
                  ? icons.FINALE_SERIES
                  : icons.FINALE_SEASON
              }
              kind={
                lastIssue.finaleType === 'newspaper'
                  ? kinds.DANGER
                  : kinds.WARNING
              }
              title={getFinaleTypeName(lastIssue.finaleType)}
            />
          ) : null}
        </div>
      </div>

      <div className={styles.airingInfo}>
        <div className={styles.airTime}>
          {formatTime(airDateUtc, timeFormat)} -{' '}
          {formatTime(endTime.toISOString(), timeFormat, {
            includeMinuteZero: true,
          })}
        </div>

        {showIssueInformation ? (
          <div className={styles.issueInfo}>
            {seasonNumber}x{padNumber(firstIssue.issueNumber, 2)}-
            {padNumber(lastIssue.issueNumber, 2)}
            {newspaper.newspaperType === 'anime' &&
            firstIssue.absoluteIssueNumber &&
            lastIssue.absoluteIssueNumber ? (
              <span className={styles.absoluteIssueNumber}>
                ({firstIssue.absoluteIssueNumber}-
                {lastIssue.absoluteIssueNumber})
              </span>
            ) : null}
          </div>
        ) : (
          <Link
            id={toggleButtonId}
            className={styles.expandContainerInline}
            aria-label={expandLabel}
            aria-expanded={false}
            aria-controls={expandedContentId}
            onPress={handleExpandPress}
          >
            <Icon name={icons.EXPAND} aria-hidden={true} />
          </Link>
        )}
      </div>

      {showIssueInformation ? (
        <Link
          id={toggleButtonId}
          className={styles.expandContainer}
          aria-label={expandLabel}
          aria-expanded={false}
          aria-controls={expandedContentId}
          onPress={handleExpandPress}
        >
          &nbsp;
          <Icon name={icons.EXPAND} aria-hidden={true} />
          &nbsp;
        </Link>
      ) : null}
    </div>
  );
}

export default CalendarEventGroup;
