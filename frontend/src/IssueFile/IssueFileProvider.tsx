import React, {
  createContext,
  PropsWithChildren,
  useContext,
  useMemo,
} from 'react';
import { IssueFile } from './IssueFile';
import useIssueFiles, { IssueFileFilter } from './useIssueFiles';

export const IssueFileContext = createContext<
  ReadonlyArray<IssueFile> | undefined
>(undefined);

export default function IssueFileProvider({
  children,
  ...filter
}: PropsWithChildren<IssueFileFilter>) {
  const { data } = useIssueFiles(filter);

  return (
    <IssueFileContext.Provider value={data}>
      {children}
    </IssueFileContext.Provider>
  );
}

function useIssueFileFromContext(id: number | undefined) {
  const issueFiles = useContext(IssueFileContext);

  return useMemo(() => {
    if (id === undefined) {
      return undefined;
    }

    return issueFiles?.find((item) => item.id === id);
  }, [id, issueFiles]);
}

export function useIssueFile(id: number | undefined) {
  const hasIssueFileContext = !!useContext(IssueFileContext);
  const contextIssueFile = useIssueFileFromContext(id);

  const { data } = useIssueFiles({
    issueFileIds: id && !hasIssueFileContext ? [id] : [],
  });

  return contextIssueFile ?? data.find((item) => item.id === id);
}

export interface NewspaperIssueFile {
  count: number;
  issuesWithFiles: number;
}
