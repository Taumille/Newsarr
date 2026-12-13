import { useQueryClient } from '@tanstack/react-query';
import { IssueEntity, getQueryKey } from 'Issue/useIssue';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import { IssueFile } from './IssueFile';

const DEFAULT_EPISODE_FILES: IssueFile[] = [];

interface NewspaperIssueFiles {
  newspaperId: number;
}

interface IssueFileIds {
  issueFileIds: number[];
}

export type IssueFileFilter = NewspaperIssueFiles | IssueFileIds;

const useIssueFiles = (params: IssueFileFilter) => {
  const result = useApiQuery<IssueFile[]>({
    path: '/issueFile',
    queryParams: { ...params },
    queryOptions: {
      enabled:
        ('newspaperId' in params && params.newspaperId !== undefined) ||
        ('issueFileIds' in params && params.issueFileIds?.length > 0),
    },
  });

  return {
    ...result,
    data: result.data ?? DEFAULT_EPISODE_FILES,
    hasIssueFiles: !!result.data?.length,
  };
};

export default useIssueFiles;

export const useDeleteIssueFile = (
  id: number,
  issueEntity: IssueEntity
) => {
  const queryClient = useQueryClient();

  const { mutate, error, isPending } = useApiMutation<unknown, void>({
    path: `/issueFile/${id}`,
    method: 'DELETE',
    mutationOptions: {
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['/issueFile'] });
        queryClient.invalidateQueries({
          queryKey: [getQueryKey(issueEntity)],
        });
      },
    },
  });

  return {
    deleteIssueFile: mutate,
    isDeleting: isPending,
    deleteError: error,
  };
};

export const useDeleteIssueFiles = () => {
  const queryClient = useQueryClient();

  const { mutate, error, isPending } = useApiMutation<unknown, IssueFileIds>({
    path: '/issueFile/bulk',
    method: 'DELETE',
    mutationOptions: {
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['/issueFile'] });
        queryClient.invalidateQueries({ queryKey: ['/issue'] });
      },
    },
  });

  return {
    deleteIssueFiles: mutate,
    isDeleting: isPending,
    deleteError: error,
  };
};

export const useUpdateIssueFiles = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    unknown,
    Partial<IssueFile>[]
  >({
    path: '/issueFile/bulk',
    method: 'PUT',
    mutationOptions: {
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['/issueFile'] });
      },
    },
  });

  return {
    updateIssueFiles: mutate,
    isUpdating: isPending,
    updateError: error,
  };
};
