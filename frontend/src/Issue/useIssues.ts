import { keepPreviousData } from '@tanstack/react-query';
import { useEffect } from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Issue from './Issue';
import { setIssueQueryKey } from './useIssue';

const DEFAULT_EPISODES: Issue[] = [];

interface NewspaperIssues {
  newspaperId: number;
}

interface SelectionIssues {
  newspaperId: number | undefined;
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
  | SelectionIssues
  | IssueIds
  | IssueFileId;

interface UseIssuesOptions {
  keepPreviousData?: boolean;
}

const useIssues = (params: IssueFilter, options: UseIssuesOptions = {}) => {
  const setQueryKey = !('isSelection' in params);

  const { isPlaceholderData, queryKey, ...result } = useApiQuery<Issue[]>({
    path: '/issue',
    queryParams:
      'isSelection' in params
        ? {
            newspaperId: params.newspaperId,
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
