import React from 'react';
import useNewspaper from 'Newspaper/useNewspaper';
import sortByProp from 'Utilities/Array/sortByProp';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

type NewspaperFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, number, string>,
  'tagList'
>;

function NewspaperFilterBuilderRowValue<T>(
  props: NewspaperFilterBuilderRowValueProps<T>
) {
  const { data: allNewspaper = [] } = useNewspaper();

  const tagList = allNewspaper
    .map((newspaper) => ({ id: newspaper.id, name: newspaper.title }))
    .sort(sortByProp('name'));

  return <FilterBuilderRowValue {...props} tagList={tagList} />;
}

export default NewspaperFilterBuilderRowValue;
