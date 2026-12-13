import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting } from 'Commands/useCommands';
import { useSingleNewspaper } from 'Newspaper/useNewspaper';
import useNewspaperQualityProfile from 'Newspaper/useNewspaperQualityProfile';

export function useNewspaperIndexItem(newspaperId: number) {
  const newspaper = useSingleNewspaper(newspaperId);
  const qualityProfile = useNewspaperQualityProfile(newspaper);

  const isRefreshingNewspaper = useCommandExecuting(
    CommandNames.RefreshNewspaper,
    {
      newspaperIds: [newspaperId],
    }
  );

  const isSearchingNewspaper = useCommandExecuting(
    CommandNames.NewspaperSearch,
    {
      newspaperId,
    }
  );

  return {
    newspaper,
    qualityProfile,
    isRefreshingNewspaper,
    isSearchingNewspaper,
  };
}

export default useNewspaperIndexItem;
