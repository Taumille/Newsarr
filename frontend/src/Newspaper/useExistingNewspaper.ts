import { useMemo } from 'react';
import useNewspaper from 'Newspaper/useNewspaper';

function useExistingNewspaper(tvdbId: number | undefined) {
  const { data: newspaper = [] } = useNewspaper();

  return useMemo(() => {
    if (tvdbId == null) {
      return undefined;
    }

    return newspaper.find((s) => s.tvdbId === tvdbId);
  }, [tvdbId, newspaper]);
}

export default useExistingNewspaper;
