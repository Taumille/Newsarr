import React from 'react';
import ProtocolLabel from 'Activity/Queue/ProtocolLabel';
import Link from 'Components/Link/Link';
import Tooltip from 'Components/Tooltip/Tooltip';
import { tooltipPositions } from 'Helpers/Props';
import IssueFormats from 'Issue/IssueFormats';
import IssueLanguages from 'Issue/IssueLanguages';
import IssueQuality from 'Issue/IssueQuality';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import formatAge from 'Utilities/Number/formatAge';
import formatBytes from 'Utilities/Number/formatBytes';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import Peers from './Peers';
import ReleaseSceneIndicator from './ReleaseSceneIndicator';
import ReleaseStatusIcons from './ReleaseStatusIcons';
import ReleaseTitle from './ReleaseTitle';
import { Release } from './useReleases';
import styles from './InteractiveSearchReleaseRow.module.css';

interface InteractiveSearchReleaseRowProps extends Release {
  actions: React.ReactNode;
}

function InteractiveSearchReleaseRow(props: InteractiveSearchReleaseRowProps) {
  const {
    decision,
    history,
    parsedInfo,
    release,
    languages,
    customFormatScore,
    customFormats,
    sceneMapping,
    mappedIssueNumbers,
    mappedAbsoluteIssueNumbers,
    issueRequested,
    actions,
  } = props;

  const { absoluteIssueNumbers, issueNumbers, isDaily, quality } = parsedInfo;

  const {
    age,
    ageHours,
    ageMinutes,
    publishDate,
    title,
    infoUrl,
    indexer,
    size,
    seeders,
    leechers,
    protocol,
  } = release;

  const { longDateFormat, timeFormat } = useUiSettingsValues();

  const customFormatScoreText = formatCustomFormatScore(
    customFormatScore,
    customFormats.length
  );

  return (
    <div className={styles.row}>
      <div className={styles.release}>
        <div className={styles.title}>
          <Link to={infoUrl}>
            <ReleaseTitle title={title} />
          </Link>
          <ReleaseSceneIndicator
            className={styles.sceneMapping}
            issueNumbers={mappedIssueNumbers}
            absoluteIssueNumbers={mappedAbsoluteIssueNumbers}
            sceneIssueNumbers={issueNumbers}
            sceneAbsoluteIssueNumbers={absoluteIssueNumbers}
            sceneMapping={sceneMapping}
            issueRequested={issueRequested}
            isDaily={isDaily}
          />
        </div>

        <div className={styles.details}>
          <IssueLanguages languages={languages} />
          <ProtocolLabel protocol={protocol} />
          <span className={styles.indexer} title={indexer}>
            {indexer}
          </span>

          <ReleaseStatusIcons
            decision={decision}
            history={history}
            release={release}
          />
        </div>
      </div>

      <div
        className={styles.age}
        title={formatDateTime(publishDate, longDateFormat, timeFormat, {
          includeSeconds: true,
        })}
      >
        {formatAge(age, ageHours, ageMinutes)}
      </div>

      <div className={styles.size}>{formatBytes(size)}</div>

      <div className={styles.peers}>
        {protocol === 'torrent' ? (
          <Peers seeders={seeders} leechers={leechers} />
        ) : null}
      </div>

      <div className={styles.quality}>
        <IssueQuality
          className={styles.qualityLabel}
          quality={quality}
          showRevision={true}
        />
      </div>

      <div className={styles.score}>
        {customFormatScoreText ? (
          <Tooltip
            anchor={customFormatScoreText}
            tooltip={<IssueFormats formats={customFormats} />}
            position={tooltipPositions.BOTTOM}
          />
        ) : null}
      </div>

      <div className={styles.actions}>{actions}</div>
    </div>
  );
}

export default InteractiveSearchReleaseRow;
