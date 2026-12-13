import React from 'react';
import { NewspaperType } from 'Newspaper/Newspaper';
import IssueNumber, { IssueNumberProps } from './IssueNumber';

interface SeasonIssueNumberProps extends IssueNumberProps {
  airDate?: string;
  newspaperType?: NewspaperType;
}

function SeasonIssueNumber(props: SeasonIssueNumberProps) {
  const { airDate, newspaperType, ...otherProps } = props;

  if (newspaperType === 'daily' && airDate) {
    return <span>{airDate}</span>;
  }

  return (
    <IssueNumber
      newspaperType={newspaperType}
      showSeasonNumber={true}
      {...otherProps}
    />
  );
}

export default SeasonIssueNumber;
