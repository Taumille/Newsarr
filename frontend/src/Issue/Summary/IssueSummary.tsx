import { useQueryClient } from '@tanstack/react-query';
import moment from 'moment-timezone';
import React, { useCallback, useContext, useEffect } from 'react';
import Issue from 'Issue/Issue';
import useIssue, { IssueEntity } from 'Issue/useIssue';
import {
  IssueFileContext,
  useIssueFile,
} from 'IssueFile/IssueFileProvider';
import { useDeleteIssueFile } from 'IssueFile/useIssueFiles';
import Newspaper from 'Newspaper/Newspaper';
import { useSingleNewspaper } from 'Newspaper/useNewspaper';
import QualityProfileName from 'Settings/Profiles/Quality/QualityProfileName';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import isBefore from 'Utilities/Date/isBefore';
import translate from 'Utilities/String/translate';
import IssueFileCard from './IssueFileCard';
import styles from './IssueSummary.module.css';

interface IssueSummaryProps {
  newspaperId: number;
  issueId: number;
  issueEntity: IssueEntity;
  issueFileId?: number;
}

function IssueSummary({
  newspaperId,
  issueId,
  issueEntity,
  issueFileId,
}: IssueSummaryProps) {
  const queryClient = useQueryClient();
  const { qualityProfileId, network } = useSingleNewspaper(newspaperId) as Newspaper;

  const { airDateUtc, overview } = useIssue(
    issueId,
    issueEntity
  ) as Issue;

  const { shortDateFormat, showRelativeDates, timeFormat } =
    useUiSettingsValues();

  const hasIssueFileContext = !!useContext(IssueFileContext);
  const issueFile = useIssueFile(issueFileId);

  const { deleteIssueFile } = useDeleteIssueFile(
    issueFileId!,
    issueEntity
  );

  const handleDeleteIssueFile = useCallback(() => {
    deleteIssueFile();
  }, [deleteIssueFile]);

  const issueFilePath = issueFile?.path;

  useEffect(() => {
    if (hasIssueFileContext && issueFileId && !issueFilePath) {
      queryClient.invalidateQueries({ queryKey: ['/issueFile'] });
    }
  }, [hasIssueFileContext, issueFileId, issueFilePath, queryClient]);

  return (
    <div>
      <div className={styles.meta}>
        <div className={styles.metaItem}>
          <span className={styles.metaLabel}>
            {isBefore(airDateUtc) ? translate('Aired') : translate('Airs')}
          </span>

          <span className={styles.metaValue}>
            {airDateUtc ? (
              <>
                {formatDateTime(airDateUtc, shortDateFormat, timeFormat, {
                  includeRelativeDay: showRelativeDates,
                })}

                {showRelativeDates ? (
                  <span className={styles.relative}>
                    {' '}
                    ({moment(airDateUtc).fromNow()})
                  </span>
                ) : null}
              </>
            ) : (
              translate('Tba')
            )}
          </span>
        </div>

        {network ? (
          <div className={styles.metaItem}>
            <span className={styles.metaLabel}>{translate('Network')}</span>
            <span className={styles.metaValue}>{network}</span>
          </div>
        ) : null}

        <div className={styles.metaItem}>
          <span className={styles.metaLabel}>
            {translate('QualityProfile')}
          </span>

          <span className={styles.metaValue}>
            <QualityProfileName qualityProfileId={qualityProfileId} />
          </span>
        </div>
      </div>

      <div className={styles.overview}>
        {overview || translate('NoIssueOverview')}
      </div>

      {issueFile?.path ? (
        <IssueFileCard
          issueFile={issueFile}
          onDeleteIssueFile={handleDeleteIssueFile}
        />
      ) : null}
    </div>
  );
}

export default IssueSummary;
