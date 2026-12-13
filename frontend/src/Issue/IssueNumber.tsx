import React from 'react';
import Icon from 'Components/Icon';
import Popover from 'Components/Tooltip/Popover';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import { AlternateTitle, NewspaperType } from 'Newspaper/Newspaper';
import padNumber from 'Utilities/Number/padNumber';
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
  seasonNumber: number;
  issueNumber: number;
  absoluteIssueNumber?: number;
  sceneSeasonNumber?: number;
  sceneIssueNumber?: number;
  sceneAbsoluteIssueNumber?: number;
  useSceneNumbering?: boolean;
  unverifiedSceneNumbering?: boolean;
  alternateTitles?: AlternateTitle[];
  newspaperType?: NewspaperType;
  showSeasonNumber?: boolean;
}

function IssueNumber(props: IssueNumberProps) {
  const {
    seasonNumber,
    issueNumber,
    absoluteIssueNumber,
    sceneSeasonNumber,
    sceneIssueNumber,
    sceneAbsoluteIssueNumber,
    useSceneNumbering = false,
    unverifiedSceneNumbering = false,
    alternateTitles: newspaperAlternateTitles = [],
    newspaperType,
    showSeasonNumber = false,
  } = props;

  const alternateTitles = filterAlternateTitles(
    newspaperAlternateTitles,
    null,
    useSceneNumbering,
    seasonNumber,
    sceneSeasonNumber
  );

  const hasSceneInformation =
    sceneSeasonNumber !== undefined ||
    sceneIssueNumber !== undefined ||
    (newspaperType === 'anime' && sceneAbsoluteIssueNumber !== undefined) ||
    !!alternateTitles.length;

  const warningMessage = getWarningMessage(
    unverifiedSceneNumbering,
    newspaperType,
    absoluteIssueNumber
  );

  return (
    <span className={styles.issueNumber}>
      {hasSceneInformation ? (
        <Popover
          anchor={
            <span>
              {showSeasonNumber && seasonNumber != null && (
                <>
                  {seasonNumber}
                  <span className={styles.separator}>x</span>
                </>
              )}

              {showSeasonNumber ? padNumber(issueNumber, 2) : issueNumber}

              {newspaperType === 'anime' && !!absoluteIssueNumber && (
                <span className={styles.absoluteIssueNumber}>
                  ({absoluteIssueNumber})
                </span>
              )}
            </span>
          }
          title={translate('SceneInformation')}
          body={
            <SceneInfo
              seasonNumber={seasonNumber}
              issueNumber={issueNumber}
              sceneSeasonNumber={sceneSeasonNumber}
              sceneIssueNumber={sceneIssueNumber}
              sceneAbsoluteIssueNumber={sceneAbsoluteIssueNumber}
              alternateTitles={alternateTitles}
              newspaperType={newspaperType}
            />
          }
          position={tooltipPositions.RIGHT}
        />
      ) : (
        <span>
          {showSeasonNumber && seasonNumber != null && (
            <>
              {seasonNumber}
              <span className={styles.separator}>x</span>
            </>
          )}

          {showSeasonNumber ? padNumber(issueNumber, 2) : issueNumber}

          {newspaperType === 'anime' && !!absoluteIssueNumber && (
            <span className={styles.absoluteIssueNumber}>
              ({absoluteIssueNumber})
            </span>
          )}
        </span>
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
