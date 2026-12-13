import useApiQuery from 'Helpers/Hooks/useApiQuery';
import History from 'typings/History';

const DEFAULT_HISTORY: History[] = [];

const useNewspaperHistory = (
  newspaperId: number,
  seasonNumber: number | undefined
) => {
  const { data, ...result } = useApiQuery<History[]>({
    path: seasonNumber === undefined ? '/history/newspaper' : '/history/season',
    queryParams: {
      newspaperId,
      seasonNumber,
    },
  });

  return {
    data: data ?? DEFAULT_HISTORY,
    ...result,
  };
};

export default useNewspaperHistory;
