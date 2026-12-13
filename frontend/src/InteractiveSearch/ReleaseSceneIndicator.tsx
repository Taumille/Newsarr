import classNames from 'classnames';
import _ from 'lodash';
import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import Icon from 'Components/Icon';
import Popover from 'Components/Tooltip/Popover';
import { icons, tooltipPositions } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './ReleaseSceneIndicator.module.css';

function formatReleaseNumber(
  issueNumbers: number[] | undefined,
  absoluteIssueNumbers: number[] | undefined
) {
  if (issueNumbers && issueNumbers.length) {
    if (issueNumbers.length > 1) {
      return `${issueNumbers[0]}-${issueNumbers[issueNumbers.length - 1]}`;
    }

    return `${issueNumbers[0]}`;
  }

  if (absoluteIssueNumbers && absoluteIssueNumbers.length) {
    if (absoluteIssueNumbers.length > 1) {
      return `${absoluteIssueNumbers[0]}-${
        absoluteIssueNumbers[absoluteIssueNumbers.length - 1]
      }`;
    }

    return absoluteIssueNumbers[0];
  }

  return null;
}

interface ReleaseSceneIndicatorProps {
  className: string;
  issueNumbers?: number[];
  absoluteIssueNumbers?: number[];
  sceneIssueNumbers?: number[];
  sceneAbsoluteIssueNumbers?: number[];
  sceneMapping?: {
    sceneOrigin?: string;
    title?: string;
    comment?: string;
  };
  issueRequested: boolean;
  isDaily: boolean;
}

function ReleaseSceneIndicator(props: ReleaseSceneIndicatorProps) {
  const {
    className,
    issueNumbers,
    absoluteIssueNumbers,
    sceneIssueNumbers,
    sceneAbsoluteIssueNumbers,
    sceneMapping = {},
    issueRequested,
    isDaily,
  } = props;

  const { sceneOrigin, title, comment } = sceneMapping;

  if (isDaily) {
    return null;
  }

  let mappingDifferent = false;

  if (sceneIssueNumbers !== undefined) {
    mappingDifferent = !_.isEqual(sceneIssueNumbers, issueNumbers);
  } else if (sceneAbsoluteIssueNumbers !== undefined) {
    mappingDifferent = !_.isEqual(
      sceneAbsoluteIssueNumbers,
      absoluteIssueNumbers
    );
  }

  if (!sceneMapping && !mappingDifferent) {
    return null;
  }

  const releaseNumber = formatReleaseNumber(
    sceneIssueNumbers,
    sceneAbsoluteIssueNumbers
  );
  const mappedNumber = formatReleaseNumber(issueNumbers, absoluteIssueNumbers);
  const messages = [];

  const isMixed = sceneOrigin === 'mixed';
  const isUnknown = sceneOrigin === 'unknown' || sceneOrigin === 'unknown:tvdb';

  let level = styles.levelNone;

  if (isMixed) {
    level = styles.levelMixed;
    messages.push(
      <div key="source">
        {translate('ReleaseSceneIndicatorSourceMessage', {
          message: comment ?? 'Source',
        })}
      </div>
    );
  } else if (isUnknown) {
    level = styles.levelUnknown;
    messages.push(
      <div key="unknown">
        {translate('ReleaseSceneIndicatorUnknownMessage')}
      </div>
    );

    if (sceneOrigin === 'unknown') {
      messages.push(
        <div key="origin">
          {translate('ReleaseSceneIndicatorAssumingScene')}.
        </div>
      );
    } else if (sceneOrigin === 'unknown:tvdb') {
      messages.push(
        <div key="origin">{translate('ReleaseSceneIndicatorAssumingTvdb')}</div>
      );
    }
  } else if (mappingDifferent) {
    level = styles.levelMapped;
  } else if (sceneOrigin) {
    level = styles.levelNormal;
  }

  if (!issueRequested) {
    if (!isMixed && !isUnknown) {
      level = styles.levelNotRequested;
    }

    if (mappedNumber) {
      messages.push(
        <div key="not-requested">
          {translate('ReleaseSceneIndicatorMappedNotRequested')}
        </div>
      );
    } else {
      messages.push(
        <div key="unknown-newspaper">
          {translate('ReleaseSceneIndicatorUnknownNewspaper')}
        </div>
      );
    }
  }

  const table = (
    <DescriptionList className={styles.descriptionList}>
      {comment !== undefined && (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Mapping')}
          data={comment}
        />
      )}

      {title !== undefined && (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Title')}
          data={title}
        />
      )}

      {releaseNumber !== undefined && (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Release')}
          data={releaseNumber ?? 'unknown'}
        />
      )}

      {releaseNumber !== undefined && (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('TheTvdb')}
          data={mappedNumber ?? 'unknown'}
        />
      )}
    </DescriptionList>
  );

  return (
    <Popover
      anchor={
        <div className={classNames(level, styles.container, className)}>
          <Icon name={icons.SCENE_MAPPING} />
        </div>
      }
      title={translate('SceneInfo')}
      body={
        <div>
          {table}
          {(messages.length && (
            <div className={styles.messages}>{messages}</div>
          )) ||
            null}
        </div>
      }
      position={tooltipPositions.RIGHT}
    />
  );
}

export default ReleaseSceneIndicator;
