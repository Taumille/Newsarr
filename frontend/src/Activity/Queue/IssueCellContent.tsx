import React from 'react';
import Issue from 'Issue/Issue';
import IssueNumber from 'Issue/IssueNumber';
import Newspaper from 'Newspaper/Newspaper';

interface IssueCellContentProps {
  issues: Issue[];
  newspaper?: Newspaper;
}

export default function IssueCellContent({
  issues,
  newspaper,
}: IssueCellContentProps) {
  if (issues.length === 0) {
    return '-';
  }

  if (issues.length === 1) {
    const issue = issues[0];

    return (
      <IssueNumber
        issueNumber={issue.issueNumber}
        airDate={issue.airDate}
        absoluteIssueNumber={issue.absoluteIssueNumber}
        newspaperType={newspaper?.newspaperType}
        alternateTitles={newspaper?.alternateTitles}
        sceneIssueNumber={issue.sceneIssueNumber}
        sceneAbsoluteIssueNumber={issue.sceneAbsoluteIssueNumber}
        unverifiedSceneNumbering={issue.unverifiedSceneNumbering}
      />
    );
  }

  const firstIssue = issues[0];
  const lastIssue = issues[issues.length - 1];

  return (
    <>
      <IssueNumber
        issueNumber={firstIssue.issueNumber}
        airDate={firstIssue.airDate}
        absoluteIssueNumber={firstIssue.absoluteIssueNumber}
        newspaperType={newspaper?.newspaperType}
        alternateTitles={newspaper?.alternateTitles}
        sceneIssueNumber={firstIssue.sceneIssueNumber}
        sceneAbsoluteIssueNumber={firstIssue.sceneAbsoluteIssueNumber}
        unverifiedSceneNumbering={firstIssue.unverifiedSceneNumbering}
      />
      {' - '}
      <IssueNumber
        issueNumber={lastIssue.issueNumber}
        airDate={lastIssue.airDate}
        absoluteIssueNumber={lastIssue.absoluteIssueNumber}
        newspaperType={newspaper?.newspaperType}
        alternateTitles={newspaper?.alternateTitles}
        sceneIssueNumber={lastIssue.sceneIssueNumber}
        sceneAbsoluteIssueNumber={lastIssue.sceneAbsoluteIssueNumber}
        unverifiedSceneNumbering={lastIssue.unverifiedSceneNumbering}
      />
    </>
  );
}
