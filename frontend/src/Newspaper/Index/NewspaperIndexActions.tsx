import React from 'react';
import IconButton from 'Components/Link/IconButton';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

interface NewspaperIndexActionsProps {
  title: string;
  className?: string;
  tabIndex?: number;
  showSearchAction: boolean;
  isRefreshingNewspaper: boolean;
  isSearchingNewspaper: boolean;
  onRefreshPress: () => void;
  onSearchPress: () => void;
  onEditNewspaperPress: () => void;
}

function NewspaperIndexActions({
  title,
  className,
  tabIndex,
  showSearchAction,
  isRefreshingNewspaper,
  isSearchingNewspaper,
  onRefreshPress,
  onSearchPress,
  onEditNewspaperPress,
}: NewspaperIndexActionsProps) {
  const refreshLabel = translate('RefreshNewspaperWithTitle', { title });
  const searchLabel = translate('SearchForMonitoredIssuesWithTitle', {
    title,
  });
  const editLabel = translate('EditNewspaperWithTitle', { title });

  return (
    <>
      <SpinnerIconButton
        className={className}
        name={icons.REFRESH}
        title={refreshLabel}
        aria-label={refreshLabel}
        isSpinning={isRefreshingNewspaper}
        tabIndex={tabIndex}
        onPress={onRefreshPress}
      />

      {showSearchAction ? (
        <SpinnerIconButton
          className={className}
          name={icons.SEARCH}
          title={searchLabel}
          aria-label={searchLabel}
          isSpinning={isSearchingNewspaper}
          tabIndex={tabIndex}
          onPress={onSearchPress}
        />
      ) : null}

      <IconButton
        className={className}
        name={icons.EDIT}
        title={editLabel}
        aria-label={editLabel}
        tabIndex={tabIndex}
        onPress={onEditNewspaperPress}
      />
    </>
  );
}

export default NewspaperIndexActions;
