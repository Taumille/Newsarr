import useApiQuery from 'Helpers/Hooks/useApiQuery';
import History from 'typings/History';

const DEFAULT_HISTORY: History[] = [];

const useNewspaperHistory = (newspaperId: number) => {
  const { data, ...result } = useApiQuery<History[]>({
    path: '/history/newspaper',
    queryParams: {
      newspaperId,
    },
  });

  return {
    data: data ?? DEFAULT_HISTORY,
    ...result,
  };
};

export default useNewspaperHistory;
