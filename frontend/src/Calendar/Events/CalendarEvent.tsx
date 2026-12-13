import classNames from 'classnames';
import moment from 'moment-timezone';
import React, { useCallback, useState } from 'react';
import { useQueueItemForIssue } from 'Activity/Queue/Details/QueueDetailsProvider';
import { useCalendarOptions } from 'Calendar/calendarOptionsStore';
import getStatusStyle from 'Calendar/getStatusStyle';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import IssueDetailsModal from 'Issue/IssueDetailsModal';
import issueEntities from 'Issue/issueEntities';
import getFinaleTypeName from 'Issue/getFinaleTypeName';
import { useIssueFile } from 'IssueFile/IssueFileProvider';
import { icons, kinds } from 'Helpers/Props';
import { useSingleNewspaper } from 'Newspaper/useNewspaper';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import formatTime from 'Utilities/Date/formatTime';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import CalendarEventQueueDetails from './CalendarEventQueueDetails';
import getCalendarStatusLabel from './getCalendarStatusLabel';
import styles from './CalendarEvent.module.css';

interface CalendarEventProps {
  id: number;
  issueId: number;
  newspaperId: number;
  issueFileId?: number;
  title: string;
  seasonNumber: number;
  issueNumber: number;
  absoluteIssueNumber?: number;
  airDateUtc: string;
  monitored: boolean;
  unverifiedSceneNumbering?: boolean;
  finaleType?: string;
  hasFile: boolean;
  grabbed?: boolean;
  onEventModalOpenToggle: (isOpen: boolean) => void;
}

function CalendarEvent(props: CalendarEventProps) {
  const {
    id,
    newspaperId,
    issueFileId,
    title,
    seasonNumber,
    issueNumber,
    absoluteIssueNumber,
    airDateUtc,
    monitored,
    unverifiedSceneNumbering,
    finaleType,
    hasFile,
    grabbed,
    onEventModalOpenToggle,
  } = props;

  const newspaper = useSingleNewspaper(newspaperId);
  const issueFile = useIssueFile(issueFileId);
  const queueItem = useQueueItemForIssue(id);

  const { longDateFormat, timeFormat } = useUiSettingsValues();

  const {
    showIssueInformation,
    showFinaleIcon,
    showSpecialIcon,
    showCutoffUnmetIcon,
    fullColorEvents,
  } = useCalendarOptions();

  const [isDetailsModalOpen, setIsDetailsModalOpen] = useState(false);

  const handlePress = useCallback(() => {
    setIsDetailsModalOpen(true);
    onEventModalOpenToggle(true);
  }, [onEventModalOpenToggle]);

  const handleDetailsModalClose = useCallback(() => {
    setIsDetailsModalOpen(false);
    onEventModalOpenToggle(false);
  }, [onEventModalOpenToggle]);

  if (!newspaper) {
    return null;
  }

  const startTime = moment(airDateUtc);
  const endTime = moment(airDateUtc).add(newspaper.runtime, 'minutes');
  const isDownloading = !!(queueItem || grabbed);
  const isMonitored = newspaper.monitored && monitored;
  const statusStyle = getStatusStyle(
    hasFile,
    isDownloading,
    startTime,
    endTime,
    isMonitored
  );
  const missingAbsoluteNumber =
    newspaper.newspaperType === 'anime' && seasonNumber > 0 && !absoluteIssueNumber;
  const eventLabel = translate('CalendarOpenIssueDetails', {
    newspaper: newspaper.title,
    issue: `${seasonNumber}x${padNumber(issueNumber, 2)}`,
    title,
    airDate: formatDateTime(airDateUtc, longDateFormat, timeFormat),
    status: getCalendarStatusLabel(statusStyle),
  });

  return (
    <div
      className={classNames(
        styles.event,
        styles[statusStyle],
        fullColorEvents && 'fullColor'
      )}
    >
      <Link
        className={styles.underlay}
        aria-label={eventLabel}
        onPress={handlePress}
      />

      <div className={styles.overlay}>
        <div className={styles.info}>
          <div className={styles.newspaperTitle}>{newspaper.title}</div>

          <div
            className={classNames(
              styles.statusContainer,
              fullColorEvents && 'fullColor'
            )}
          >
            {missingAbsoluteNumber ? (
              <Icon
                className={styles.statusIcon}
                name={icons.WARNING}
                kind={kinds.WARNING}
                title={translate('IssueMissingAbsoluteNumber')}
              />
            ) : null}

            {unverifiedSceneNumbering && !missingAbsoluteNumber ? (
              <Icon
                className={styles.statusIcon}
                name={icons.WARNING}
                kind={kinds.WARNING}
                title={translate('SceneNumberNotVerified')}
              />
            ) : null}

            {queueItem ? (
              <span className={styles.statusIcon}>
                <CalendarEventQueueDetails {...queueItem} />
              </span>
            ) : null}

            {!queueItem && grabbed ? (
              <Icon
                className={styles.statusIcon}
                name={icons.DOWNLOADING}
                title={translate('IssueIsDownloading')}
              />
            ) : null}

            {showCutoffUnmetIcon &&
            !!issueFile &&
            issueFile.qualityCutoffNotMet ? (
              <Icon
                className={styles.statusIcon}
                name={icons.CUTOFF_NOT_MET}
                kind={kinds.WARNING}
                title={translate('QualityCutoffNotMet')}
              />
            ) : null}

            {issueNumber === 1 && seasonNumber > 0 ? (
              <Icon
                className={styles.statusIcon}
                name={icons.PREMIERE}
                kind={kinds.INFO}
                title={
                  seasonNumber === 1
                    ? translate('NewspaperPremiere')
                    : translate('SeasonPremiere')
                }
              />
            ) : null}

            {showFinaleIcon && finaleType ? (
              <Icon
                className={styles.statusIcon}
                name={
                  finaleType === 'newspaper'
                    ? icons.FINALE_SERIES
                    : icons.FINALE_SEASON
                }
                kind={finaleType === 'newspaper' ? kinds.DANGER : kinds.WARNING}
                title={getFinaleTypeName(finaleType)}
              />
            ) : null}

            {showSpecialIcon && (issueNumber === 0 || seasonNumber === 0) ? (
              <Icon
                className={styles.statusIcon}
                name={icons.SPECIAL}
                kind={kinds.PINK}
                title={translate('Special')}
              />
            ) : null}
          </div>
        </div>

        {showIssueInformation ? (
          <div className={styles.issueInfo}>
            <div className={styles.issueTitle}>{title}</div>

            <div>
              {seasonNumber}x{padNumber(issueNumber, 2)}
              {newspaper.newspaperType === 'anime' && absoluteIssueNumber ? (
                <span className={styles.absoluteIssueNumber}>
                  ({absoluteIssueNumber})
                </span>
              ) : null}
            </div>
          </div>
        ) : null}

        <div className={styles.airTime}>
          {formatTime(airDateUtc, timeFormat)} -{' '}
          {formatTime(endTime.toISOString(), timeFormat, {
            includeMinuteZero: true,
          })}
        </div>
      </div>

      <IssueDetailsModal
        isOpen={isDetailsModalOpen}
        issueId={id}
        issueEntity={issueEntities.CALENDAR}
        newspaperId={newspaper.id}
        issueTitle={title}
        onModalClose={handleDetailsModalClose}
      />
    </div>
  );
}

export default CalendarEvent;
