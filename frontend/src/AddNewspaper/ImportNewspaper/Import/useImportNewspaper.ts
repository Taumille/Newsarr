import { useQueryClient } from '@tanstack/react-query';
import { useCallback } from 'react';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import Newspaper from 'Newspaper/Newspaper';
import {
  getImportNewspaperItems,
  removeImportNewspaperItemByPath,
} from './importNewspaperStore';

export const useImportNewspaper = () => {
  const queryClient = useQueryClient();

  const { isPending, error, mutate } = useApiMutation<Newspaper[], Newspaper[]>(
    {
      path: '/newspaper/import',
      method: 'POST',
      mutationOptions: {
        onSuccess: (data, newNewspaper) => {
          queryClient.invalidateQueries({ queryKey: ['/rootFolder'] });
          queryClient.setQueryData<Newspaper[]>(
            ['/newspaper'],
            (oldNewspaper) => {
              if (!oldNewspaper) {
                return data;
              }

              return [...oldNewspaper, ...data];
            }
          );

          newNewspaper.forEach((newspaper) => {
            removeImportNewspaperItemByPath(newspaper.path);
          });
        },
      },
    }
  );

  const importNewspaper = useCallback(
    (ids: string[]) => {
      const items = getImportNewspaperItems(ids);
      const addedIds: string[] = [];

      const allNewNewspaper = ids.reduce<Newspaper[]>((acc, id) => {
        const item = items.find((i) => i.id === id);
        const selectedNewspaper = item?.selectedNewspaper;

        // Make sure we have a selected newspaper and the same newspaper hasn't been added yet.
        if (
          selectedNewspaper &&
          !acc.some((a) => a.tvdbId === selectedNewspaper.tvdbId)
        ) {
          const newNewspaper: Newspaper = {
            ...selectedNewspaper,
            monitored: true,
            monitorNewItems: 'all',
            qualityProfileId: item.qualityProfileId,
            path: item.path,
            newspaperType: item.newspaperType,
            language: item.language,
            addOptions: {
              monitor: item.monitor,
              searchForMissingIssues: false,
              searchForCutoffUnmetIssues: false,
            },
            tags: [],
          };

          newNewspaper.path = item.path;

          addedIds.push(id);
          acc.push(newNewspaper);
        }

        return acc;
      }, []);

      if (allNewNewspaper.length > 0) {
        mutate(allNewNewspaper);
      }
    },
    [mutate]
  );

  return {
    isImporting: isPending,
    importError: error,
    importNewspaper,
  };
};
