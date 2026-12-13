import React, { PropsWithChildren } from 'react';
import QueueDetailsProvider from 'Activity/Queue/Details/QueueDetailsProvider';
import { IssueFileContext } from 'IssueFile/IssueFileProvider';
import useIssueFiles from 'IssueFile/useIssueFiles';

function NewspaperDetailsProvider({
  newspaperId,
  children,
}: PropsWithChildren<{ newspaperId: number }>) {
  const { data } = useIssueFiles({ newspaperId });

  return (
    <QueueDetailsProvider newspaperId={newspaperId}>
      <IssueFileContext.Provider value={data}>
        {children}
      </IssueFileContext.Provider>
    </QueueDetailsProvider>
  );
}

export default NewspaperDetailsProvider;
