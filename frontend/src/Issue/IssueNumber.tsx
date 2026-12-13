import React from 'react';
import Icon from 'Components/Icon';
import Popover from 'Components/Tooltip/Popover';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import { AlternateTitle, NewspaperType } from 'Newspaper/Newspaper';
import filterAlternateTitles from 'Utilities/Newspaper/filterAlternateTitles';
import translate from 'Utilities/String/translate';
import SceneInfo from './SceneInfo';
import styles from './IssueNumber.module.css';

function getWarningMessage(
  unverifiedSceneNumbering: boolean,
  newspaperType: NewspaperType | undefined,
  absoluteIssueNumber: number | undefined
) {
  const messages = [];

  if (unverifiedSceneNumbering) {
    messages.push(translate('SceneNumberNotVerified'));
  }

  if (newspaperType === 'anime' && !absoluteIssueNumber) {
    messages.push(translate('IssueMissingAbsoluteNumber'));
  }

  return messages.join('\n');
}

export interface IssueNumberProps {
  issueNumber: number;
  airDate?: string;
  absoluteIssueNumber?: number;
  sceneIssueNumber?: number;
  sceneAbsoluteIssueNumber?: number;
  useSceneNumbering?: boolean;
  unverifiedSceneNumbering?: boolean;
  alternateTitles?: AlternateTitle[];
  newspaperType?: NewspaperType;
}

function IssueNumber(props: IssueNumberProps) {
  const {
    issueNumber,
    airDate,
    absoluteIssueNumber,
    sceneIssueNumber,
    sceneAbsoluteIssueNumber,
    useSceneNumbering = false,
    unverifiedSceneNumbering = false,
    alternateTitles: newspaperAlternateTitles = [],
    newspaperType,
  } = props;

  const alternateTitles = filterAlternateTitles(
    newspaperAlternateTitles,
    null,
    useSceneNumbering
  );

  const hasSceneInformation =
    sceneIssueNumber !== undefined ||
    (newspaperType === 'anime' && sceneAbsoluteIssueNumber !== undefined) ||
    !!alternateTitles.length;

  const warningMessage = getWarningMessage(
    unverifiedSceneNumbering,
    newspaperType,
    absoluteIssueNumber
  );

  const isDaily = newspaperType === 'daily';
  const display = isDaily && airDate ? airDate : issueNumber;

  const number = (
    <span>
      {display}

      {newspaperType === 'anime' && !!absoluteIssueNumber && (
        <span className={styles.absoluteIssueNumber}>
          ({absoluteIssueNumber})
        </span>
      )}
    </span>
  );

  return (
    <span className={styles.issueNumber}>
      {hasSceneInformation ? (
        <Popover
          anchor={number}
          title={translate('SceneInformation')}
          body={
            <SceneInfo
              issueNumber={issueNumber}
              sceneIssueNumber={sceneIssueNumber}
              sceneAbsoluteIssueNumber={sceneAbsoluteIssueNumber}
              alternateTitles={alternateTitles}
              newspaperType={newspaperType}
            />
          }
          position={tooltipPositions.RIGHT}
        />
      ) : (
        number
      )}

      {warningMessage ? (
        <Icon
          titleWrapperClassName={styles.warning}
          name={icons.WARNING}
          kind={kinds.WARNING}
          title={warningMessage}
        />
      ) : null}
    </span>
  );
}

export default IssueNumber;
