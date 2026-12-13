import classNames from 'classnames';
import React, { useCallback } from 'react';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import formatSeason from 'Season/formatSeason';
import { Statistics } from 'Newspaper/Newspaper';
import { useToggleSeasonMonitored } from 'Newspaper/useNewspaper';
import translate from 'Utilities/String/translate';
import styles from './SeasonPassSeason.module.css';

interface SeasonPassSeasonProps {
  newspaperId: number;
  seasonNumber: number;
  monitored: boolean;
  statistics: Statistics;
}

function SeasonPassSeason(props: SeasonPassSeasonProps) {
  const {
    newspaperId,
    seasonNumber,
    monitored,
    statistics = {
      issueFileCount: 0,
      totalIssueCount: 0,
      percentOfIssues: 0,
    },
  } = props;

  const { issueFileCount, totalIssueCount, percentOfIssues } = statistics;

  const { toggleSeasonMonitored, isTogglingSeasonMonitored } =
    useToggleSeasonMonitored(newspaperId);
  const onSeasonMonitoredPress = useCallback(() => {
    toggleSeasonMonitored({ seasonNumber, monitored: !monitored });
  }, [seasonNumber, monitored, toggleSeasonMonitored]);

  return (
    <div className={styles.season}>
      <div className={styles.info}>
        <MonitorToggleButton
          monitored={monitored}
          isSaving={isTogglingSeasonMonitored}
          onPress={onSeasonMonitoredPress}
        />

        <span>{formatSeason(seasonNumber, true)}</span>
      </div>

      <div
        className={classNames(
          styles.issues,
          percentOfIssues === 100 && styles.allIssues
        )}
        title={translate('SeasonPassIssuesDownloaded', {
          issueFileCount,
          totalIssueCount,
        })}
      >
        {totalIssueCount === 0
          ? '0/0'
          : `${issueFileCount}/${totalIssueCount}`}
      </div>
    </div>
  );
}

export default SeasonPassSeason;
