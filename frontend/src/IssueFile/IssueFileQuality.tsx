import React from 'react';
import Label from 'Components/Label';
import IssueQuality from 'Issue/IssueQuality';
import translate from 'Utilities/String/translate';
import { useIssueFile } from './IssueFileProvider';

interface IssueFileQualityProps {
  issueFileId: number | undefined;
}

function IssueFileQuality({ issueFileId }: IssueFileQualityProps) {
  const issueFile = useIssueFile(issueFileId);

  if (!issueFile?.quality) {
    return <Label>{translate('Unknown')}</Label>;
  }

  return <IssueQuality quality={issueFile.quality} />;
}

export default IssueFileQuality;
