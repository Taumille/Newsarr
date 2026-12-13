import useApiQuery from 'Helpers/Hooks/useApiQuery';
import History from 'typings/History';

const DEFAULT_HISTORY: History[] = [];

const useIssueHistory = (issueId: number) => {
  const { data, ...result } = useApiQuery<History[]>({
    path: '/history/issue',
    queryParams: {
      issueId,
    },
  });

  return {
    data: data ?? DEFAULT_HISTORY,
    ...result,
  };
};

export default useIssueHistory;
