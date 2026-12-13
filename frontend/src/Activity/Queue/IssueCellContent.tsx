import React from 'react';
import Issue from 'Issue/Issue';
import SeasonIssueNumber from 'Issue/SeasonIssueNumber';
import formatSeasonNumbers from 'Season/formatSeasonNumbers';
import Newspaper from 'Newspaper/Newspaper';

interface IssueCellContentProps {
  issues: Issue[];
  isFullSeason: boolean;
  seasonNumbers: number[];
  newspaper?: Newspaper;
}

export default function IssueCellContent({
  issues,
  isFullSeason,
  seasonNumbers,
  newspaper,
}: IssueCellContentProps) {
  if (issues.length === 0) {
    return '-';
  }

  if (isFullSeason && seasonNumbers.length) {
    return formatSeasonNumbers(seasonNumbers);
  }

  if (issues.length === 1) {
    const issue = issues[0];

    return (
      <SeasonIssueNumber
        seasonNumber={issue.seasonNumber}
        issueNumber={issue.issueNumber}
        absoluteIssueNumber={issue.absoluteIssueNumber}
        newspaperType={newspaper?.newspaperType}
        alternateTitles={newspaper?.alternateTitles}
        sceneSeasonNumber={issue.sceneSeasonNumber}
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
      <SeasonIssueNumber
        seasonNumber={firstIssue.seasonNumber}
        issueNumber={firstIssue.issueNumber}
        absoluteIssueNumber={firstIssue.absoluteIssueNumber}
        newspaperType={newspaper?.newspaperType}
        alternateTitles={newspaper?.alternateTitles}
        sceneSeasonNumber={firstIssue.sceneSeasonNumber}
        sceneIssueNumber={firstIssue.sceneIssueNumber}
        sceneAbsoluteIssueNumber={firstIssue.sceneAbsoluteIssueNumber}
        unverifiedSceneNumbering={firstIssue.unverifiedSceneNumbering}
      />
      {' - '}
      <SeasonIssueNumber
        seasonNumber={lastIssue.seasonNumber}
        issueNumber={lastIssue.issueNumber}
        absoluteIssueNumber={lastIssue.absoluteIssueNumber}
        newspaperType={newspaper?.newspaperType}
        alternateTitles={newspaper?.alternateTitles}
        sceneSeasonNumber={lastIssue.sceneSeasonNumber}
        sceneIssueNumber={lastIssue.sceneIssueNumber}
        sceneAbsoluteIssueNumber={lastIssue.sceneAbsoluteIssueNumber}
        unverifiedSceneNumbering={lastIssue.unverifiedSceneNumbering}
      />
    </>
  );
}
