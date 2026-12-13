import React, { useMemo } from 'react';
import { Season } from 'Newspaper/Newspaper';
import translate from 'Utilities/String/translate';
import SeasonPassSeason from './SeasonPassSeason';
import styles from './SeasonDetails.module.css';

interface SeasonDetailsProps {
  newspaperId: number;
  seasons: Season[];
}

function SeasonDetails(props: SeasonDetailsProps) {
  const { newspaperId, seasons } = props;

  const latestSeasons = useMemo(() => {
    return seasons.slice(Math.max(seasons.length - 25, 0));
  }, [seasons]);

  return (
    <div className={styles.seasons}>
      {latestSeasons.map((season) => {
        const { seasonNumber, monitored, statistics } = season;

        return (
          <SeasonPassSeason
            key={seasonNumber}
            newspaperId={newspaperId}
            seasonNumber={seasonNumber}
            monitored={monitored}
            statistics={statistics}
          />
        );
      })}

      {latestSeasons.length < seasons.length ? (
        <div className={styles.truncated}>
          {translate('SeasonPassTruncated')}
        </div>
      ) : null}
    </div>
  );
}

export default SeasonDetails;
