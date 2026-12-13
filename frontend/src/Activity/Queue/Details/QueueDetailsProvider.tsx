import React, {
  createContext,
  PropsWithChildren,
  useContext,
  useMemo,
} from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Queue from 'typings/Queue';

interface IssueDetails {
  issueIds: number[];
}

interface NewspaperDetails {
  newspaperId: number;
}

interface AllDetails {
  all: boolean;
}

type QueueDetailsFilter = AllDetails | IssueDetails | NewspaperDetails;

const QueueDetailsContext = createContext<ReadonlyArray<Queue> | undefined>(
  undefined
);

const HasQueueDetailsContext = createContext(false);

export default function QueueDetailsProvider({
  children,
  ...filter
}: PropsWithChildren<QueueDetailsFilter>) {
  const { data } = useApiQuery<Queue[]>({
    path: '/queue/details',
    queryParams: { ...filter },
    queryOptions: {
      enabled: Object.keys(filter).length > 0,
    },
  });

  return (
    <HasQueueDetailsContext.Provider value={true}>
      <QueueDetailsContext.Provider value={data}>
        {children}
      </QueueDetailsContext.Provider>
    </HasQueueDetailsContext.Provider>
  );
}

export function IssueQueueDetailsProvider({
  issueIds,
  children,
}: PropsWithChildren<IssueDetails>) {
  const hasQueueDetails = useContext(HasQueueDetailsContext);

  if (hasQueueDetails) {
    return <>{children}</>;
  }

  return (
    <QueueDetailsProvider issueIds={issueIds}>
      {children}
    </QueueDetailsProvider>
  );
}

export function useIsQueueDetailsLoaded() {
  return useContext(QueueDetailsContext) !== undefined;
}

export function useQueueItemForIssue(issueId: number) {
  const queue = useContext(QueueDetailsContext);

  return useMemo(() => {
    return queue?.find((item) => item.issueIds?.includes(issueId));
  }, [issueId, queue]);
}

export function useIsDownloadingIssues(issueIds: number[]) {
  const queue = useContext(QueueDetailsContext);

  return useMemo(() => {
    if (!queue) {
      return false;
    }

    return queue.some((item) =>
      item.issueIds?.some((e) => issueIds.includes(e))
    );
  }, [issueIds, queue]);
}

export interface NewspaperQueueDetails {
  count: number;
  issuesWithFiles: number;
}

export function useQueueDetailsForNewspaper(
  newspaperId: number,
  seasonNumber?: number
) {
  const queue = useContext(QueueDetailsContext);

  return useMemo<NewspaperQueueDetails>(() => {
    if (!queue) {
      return { count: 0, issuesWithFiles: 0 };
    }

    return queue.reduce<NewspaperQueueDetails>(
      (acc: NewspaperQueueDetails, item) => {
        if (
          item.trackedDownloadState === 'imported' ||
          item.newspaperId !== newspaperId
        ) {
          return acc;
        }

        if (seasonNumber != null) {
          const season = item.seasons?.find(
            (s) => s.seasonNumber === seasonNumber
          );

          acc.count += season?.issueCount ?? 0;
          acc.issuesWithFiles += season?.issuesWithFilesCount ?? 0;

          return acc;
        }

        acc.count += item.issueIds.length;
        acc.issuesWithFiles += item.issuesWithFilesCount;

        return acc;
      },
      {
        count: 0,
        issuesWithFiles: 0,
      }
    );
  }, [newspaperId, seasonNumber, queue]);
}

export const useQueueDetails = () => {
  return useContext(QueueDetailsContext) ?? [];
};
