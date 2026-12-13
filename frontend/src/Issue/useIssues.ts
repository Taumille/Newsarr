import { keepPreviousData } from '@tanstack/react-query';
import { useEffect, useMemo } from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import Issue from './Issue';
import { useIssueOptions } from './issueOptionsStore';
import { setIssueQueryKey } from './useIssue';

const DEFAULT_EPISODES: Issue[] = [];

interface NewspaperIssues {
  newspaperId: number;
}

interface SeasonIssues {
  newspaperId: number | undefined;
  seasonNumber: number | undefined;
  isSelection: boolean;
}

interface IssueIds {
  issueIds: number[];
}

interface IssueFileId {
  issueFileId: number;
}

export type IssueFilter =
  | NewspaperIssues
  | SeasonIssues
  | IssueIds
  | IssueFileId;

interface UseIssuesOptions {
  keepPreviousData?: boolean;
}

const useIssues = (
  params: IssueFilter,
  options: UseIssuesOptions = {}
) => {
  const setQueryKey = !('isSelection' in params);

  const { isPlaceholderData, queryKey, ...result } = useApiQuery<Issue[]>({
    path: '/issue',
    queryParams:
      'isSelection' in params
        ? {
            newspaperId: params.newspaperId,
            seasonNumber: params.seasonNumber,
          }
        : { ...params },
    queryOptions: {
      enabled:
        ('newspaperId' in params && params.newspaperId !== undefined) ||
        ('issueIds' in params && params.issueIds?.length > 0) ||
        ('issueFileId' in params && params.issueFileId !== undefined),
      placeholderData: options.keepPreviousData ? keepPreviousData : undefined,
    },
  });

  useEffect(() => {
    if (setQueryKey && !isPlaceholderData) {
      setIssueQueryKey('issues', queryKey);
    }
  }, [setQueryKey, isPlaceholderData, queryKey]);

  return {
    ...result,
    isPlaceholderData,
    queryKey,
    data: result.data ?? DEFAULT_EPISODES,
  };
};

export default useIssues;

export const useSeasonIssues = (newspaperId: number, seasonNumber: number) => {
  const { data, ...result } = useIssues({ newspaperId });
  const { sortKey, sortDirection } = useIssueOptions();

  const seasonIssues = useMemo(() => {
    const { data: seasonIssues } = clientSideFilterAndSort(
      data.filter((issue) => issue.seasonNumber === seasonNumber),
      {
        sortKey,
        sortDirection,
      }
    );

    return seasonIssues;
  }, [data, seasonNumber, sortKey, sortDirection]);

  return {
    ...result,
    data: seasonIssues,
  };
};
