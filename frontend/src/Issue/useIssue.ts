import { QueryKey, useQueryClient } from '@tanstack/react-query';
import { create } from 'zustand';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import { PagedQueryResponse } from 'Helpers/Hooks/usePagedApiQuery';
import { CalendarItem } from 'typings/Calendar';
import Issue from './Issue';

export type IssueEntity =
  | 'calendar'
  | 'issues'
  | 'interactiveImport.issues'
  | 'wanted.cutoffUnmet'
  | 'wanted.missing';

interface IssueQueryKeyStore {
  calendar: QueryKey | null;
  issues: QueryKey | null;
  cutoffUnmet: QueryKey | null;
  missing: QueryKey | null;
}

const issueQueryKeyStore = create<IssueQueryKeyStore>(() => ({
  calendar: null,
  issues: null,
  cutoffUnmet: null,
  missing: null,
}));

export const getQueryKey = (issueEntity: IssueEntity) => {
  switch (issueEntity) {
    case 'calendar':
      return issueQueryKeyStore.getState().calendar;
    case 'issues':
      return issueQueryKeyStore.getState().issues;
    case 'wanted.cutoffUnmet':
      return issueQueryKeyStore.getState().cutoffUnmet;
    case 'wanted.missing':
      return issueQueryKeyStore.getState().missing;
    default:
      return null;
  }
};

export const setIssueQueryKey = (
  issueEntity: IssueEntity,
  queryKey: QueryKey | null
) => {
  switch (issueEntity) {
    case 'calendar':
      issueQueryKeyStore.setState({ calendar: queryKey });
      break;
    case 'issues':
      issueQueryKeyStore.setState({ issues: queryKey });
      break;
    case 'wanted.cutoffUnmet':
      issueQueryKeyStore.setState({ cutoffUnmet: queryKey });
      break;
    case 'wanted.missing':
      issueQueryKeyStore.setState({ missing: queryKey });
      break;
    default:
      break;
  }
};

const useIssue = (
  issueId: number | undefined,
  issueEntity: IssueEntity
) => {
  const queryClient = useQueryClient();
  const queryKey = getQueryKey(issueEntity);

  if (issueEntity === 'calendar') {
    return queryKey
      ? queryClient
          .getQueryData<CalendarItem[]>(queryKey)
          ?.find((e) => e.id === issueId)
      : undefined;
  }

  if (issueEntity === 'issues') {
    return queryKey
      ? queryClient
          .getQueryData<Issue[]>(queryKey)
          ?.find((e) => e.id === issueId)
      : undefined;
  }

  if (
    issueEntity === 'wanted.cutoffUnmet' ||
    issueEntity === 'wanted.missing'
  ) {
    return queryKey
      ? queryClient
          .getQueryData<PagedQueryResponse<Issue>>(queryKey)
          ?.records?.find((e) => e.id === issueId)
      : undefined;
  }

  return undefined;
};

export default useIssue;

interface ToggleIssuesMonitored {
  issueIds: number[];
  monitored: boolean;
}

export const useToggleIssuesMonitored = (queryKey: QueryKey) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, variables } = useApiMutation<
    unknown,
    ToggleIssuesMonitored
  >({
    path: '/issue/monitor',
    method: 'PUT',
    mutationOptions: {
      onSuccess: (_data, variables) => {
        queryClient.setQueryData<
          Issue[] | PagedQueryResponse<Issue> | undefined
        >(queryKey, (oldData) => {
          if (!oldData) {
            return oldData;
          }

          if ('records' in oldData) {
            return {
              ...oldData,
              records: oldData.records.map((record) => {
                if (variables.issueIds.includes(record.id)) {
                  return {
                    ...record,
                    monitored: variables.monitored,
                  };
                }

                return record;
              }),
            };
          }

          return oldData.map((oldIssue) => {
            if (variables.issueIds.includes(oldIssue.id)) {
              return {
                ...oldIssue,
                monitored: variables.monitored,
              };
            }

            return oldIssue;
          });
        });

        queryClient.invalidateQueries({ queryKey });
      },
    },
  });

  return {
    toggleIssuesMonitored: mutate,
    isToggling: isPending,
    togglingIssueIds: variables?.issueIds ?? [],
    togglingMonitored: variables?.monitored,
  };
};

const DEFAULT_EPISODES: Issue[] = [];

export const useIssuesWithIds = (issueIds: number[]) => {
  const queryClient = useQueryClient();
  const queryKey = issueQueryKeyStore((state) => state.issues);

  return queryKey
    ? queryClient
        .getQueryData<Issue[]>(queryKey)
        ?.filter((e) => issueIds.includes(e.id)) ?? DEFAULT_EPISODES
    : DEFAULT_EPISODES;
};
