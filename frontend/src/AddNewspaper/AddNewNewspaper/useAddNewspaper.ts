import { useQueryClient } from '@tanstack/react-query';
import AddNewspaper from 'AddNewspaper/AddNewspaper';
import { AddNewspaperOptions } from 'AddNewspaper/addNewspaperOptionsStore';
import useApiMutation, {
  addOrUpdateQueryClientItem,
} from 'Helpers/Hooks/useApiMutation';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Language from 'Language/Language';
import Newspaper from 'Newspaper/Newspaper';

interface AddNewspaperPayload
  extends AddNewspaper,
    Omit<
      AddNewspaperOptions,
      'monitor' | 'searchForMissingIssues' | 'searchForCutoffUnmetIssues'
    > {
  language: Language;
}

const DEFAULT_SERIES: AddNewspaper[] = [];

export const useLookupNewspaper = (
  query: string,
  language: Language,
  isEnabled = true
) => {
  const result = useApiQuery<AddNewspaper[]>({
    path: '/newspaper/lookup',
    queryParams: {
      term: query,
      language: language.id,
    },
    queryOptions: {
      enabled: isEnabled && !!query,
      // Disable refetch on window focus to prevent refetching when the user switch tabs
      refetchOnWindowFocus: false,
    },
  });

  return {
    ...result,
    data: result.data ?? DEFAULT_SERIES,
  };
};

export const useAddNewspaper = () => {
  const queryClient = useQueryClient();

  const { isPending, error, mutate } = useApiMutation<Newspaper, AddNewspaperPayload>(
    {
      path: '/newspaper',
      method: 'POST',
      mutationOptions: {
        onSuccess: (newNewspaper) => {
          queryClient.setQueryData<Newspaper[]>(['/newspaper'], (oldNewspaper = []) =>
            addOrUpdateQueryClientItem(oldNewspaper, newNewspaper, 'id')
          );
        },
      },
    }
  );

  return {
    isAdding: isPending,
    addError: error,
    addNewspaper: mutate,
  };
};
