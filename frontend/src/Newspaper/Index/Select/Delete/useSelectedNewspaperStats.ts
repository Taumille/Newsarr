import { useMemo } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import Newspaper from 'Newspaper/Newspaper';
import useNewspaper from 'Newspaper/useNewspaper';
import sortByProp from 'Utilities/Array/sortByProp';

function useSelectedNewspaperStats() {
  const { data: allNewspaper } = useNewspaper();
  const { useSelectedIds } = useSelect<Newspaper>();
  const newspaperIds = useSelectedIds();

  const newspaper = useMemo((): Newspaper[] => {
    const newspaperList = newspaperIds.map((id) => {
      return allNewspaper.find((s) => s.id === id);
    }) as Newspaper[];

    return newspaperList.sort(sortByProp('sortTitle'));
  }, [allNewspaper, newspaperIds]);

  const { totalIssueFileCount, totalSizeOnDisk } = useMemo(() => {
    return newspaper.reduce(
      (acc, { statistics = {} }) => {
        const { issueFileCount = 0, sizeOnDisk = 0 } = statistics;

        acc.totalIssueFileCount += issueFileCount;
        acc.totalSizeOnDisk += sizeOnDisk;

        return acc;
      },
      {
        totalIssueFileCount: 0,
        totalSizeOnDisk: 0,
      }
    );
  }, [newspaper]);

  return {
    newspaper,
    newspaperIds,
    totalIssueFileCount,
    totalSizeOnDisk,
  };
}

export default useSelectedNewspaperStats;
