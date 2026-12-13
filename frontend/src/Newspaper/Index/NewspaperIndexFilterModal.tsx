import React, { useCallback } from 'react';
import FilterModal, { FilterModalProps } from 'Components/Filter/FilterModal';
import Newspaper from 'Newspaper/Newspaper';
import { setNewspaperOption } from 'Newspaper/newspaperOptionsStore';
import useNewspaper, { FILTER_BUILDER } from 'Newspaper/useNewspaper';

type NewspaperIndexFilterModalProps = FilterModalProps<Newspaper>;

export default function NewspaperIndexFilterModal(
  props: NewspaperIndexFilterModalProps
) {
  const { data: sectionItems } = useNewspaper();

  const dispatchSetFilter = useCallback(
    ({ selectedFilterKey }: { selectedFilterKey: string | number }) => {
      setNewspaperOption('selectedFilterKey', selectedFilterKey);
    },
    []
  );

  return (
    <FilterModal
      {...props}
      sectionItems={sectionItems}
      filterBuilderProps={FILTER_BUILDER}
      customFilterType="newspaper"
      dispatchSetFilter={dispatchSetFilter}
    />
  );
}
