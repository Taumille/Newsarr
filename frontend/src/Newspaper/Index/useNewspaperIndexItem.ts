import { maxBy } from 'lodash';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting } from 'Commands/useCommands';
import { Season } from 'Newspaper/Newspaper';
import { useSingleNewspaper } from 'Newspaper/useNewspaper';
import useNewspaperQualityProfile from 'Newspaper/useNewspaperQualityProfile';

export function useNewspaperIndexItem(newspaperId: number) {
  const newspaper = useSingleNewspaper(newspaperId);
  const qualityProfile = useNewspaperQualityProfile(newspaper);

  const isRefreshingNewspaper = useCommandExecuting(CommandNames.RefreshNewspaper, {
    newspaperIds: [newspaperId],
  });

  const isSearchingNewspaper = useCommandExecuting(CommandNames.NewspaperSearch, {
    newspaperId,
  });

  const latestSeason: Season | undefined = maxBy(
    newspaper?.seasons || [],
    (season) => season.seasonNumber
  );

  return {
    newspaper,
    qualityProfile,
    latestSeason,
    isRefreshingNewspaper,
    isSearchingNewspaper,
  };
}

export default useNewspaperIndexItem;
