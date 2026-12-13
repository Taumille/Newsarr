import { useMemo } from 'react';
import useNewspaper from 'Newspaper/useNewspaper';
import { useImportListsData } from 'Settings/ImportLists/ImportLists/useImportLists';

function useQualityProfileInUse(id: number | undefined) {
  const { data: newspaper = [] } = useNewspaper();
  const importLists = useImportListsData();

  return useMemo(() => {
    if (!id) {
      return {
        newspaperCount: 0,
        importsCount: 0,
      };
    }

    return {
      newspaperCount: newspaper.filter((s) => s.qualityProfileId === id).length,
      importListCount: importLists.filter(
        (list) => list.qualityProfileId === id
      ).length,
    };
  }, [id, newspaper, importLists]);
}

export default useQualityProfileInUse;
