import React from 'react';
import Popover from 'Components/Tooltip/Popover';
import Issue from 'Issue/Issue';
import IssueTitleLink from 'Issue/IssueTitleLink';
import Newspaper from 'Newspaper/Newspaper';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import styles from './IssueTitleCellContent.module.css';

interface IssueTitleCellContentProps {
  issues: Issue[];
  isMultiSeason: boolean;
  newspaper?: Newspaper;
}

export default function IssueTitleCellContent({
  issues,
  isMultiSeason,
  newspaper,
}: IssueTitleCellContentProps) {
  if (issues.length === 0 || !newspaper) {
    return '-';
  }

  if (issues.length === 1) {
    const issue = issues[0];

    return (
      <IssueTitleLink
        issueId={issue.id}
        newspaperId={newspaper.id}
        issueTitle={issue.title}
        issueEntity="issues"
      />
    );
  }

  return (
    <Popover
      anchor={
        <span className={styles.multiple}>{translate('MultipleIssues')}</span>
      }
      title={translate('IssueTitles')}
      body={
        <>
          {issues.map((issue) => {
            return (
              <div key={issue.id} className={styles.row}>
                <div className={styles.issueNumber}>
                  {isMultiSeason
                    ? `${issue.seasonNumber}x${padNumber(
                        issue.issueNumber,
                        2
                      )}`
                    : issue.issueNumber}
                </div>

                <IssueTitleLink
                  issueId={issue.id}
                  newspaperId={newspaper.id}
                  issueTitle={issue.title}
                  issueEntity="issues"
                />
              </div>
            );
          })}
        </>
      }
      position="right"
    />
  );
}
