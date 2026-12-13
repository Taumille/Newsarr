import React from 'react';
import IssueLanguages from 'Issue/IssueLanguages';
import { useIssueFile } from './IssueFileProvider';

interface IssueFileLanguagesProps {
  issueFileId: number | undefined;
}

function IssueFileLanguages({ issueFileId }: IssueFileLanguagesProps) {
  const issueFile = useIssueFile(issueFileId);

  return <IssueLanguages languages={issueFile?.languages ?? []} />;
}

export default IssueFileLanguages;
