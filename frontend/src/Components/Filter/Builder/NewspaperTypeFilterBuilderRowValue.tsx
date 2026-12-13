import React from 'react';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

const newspaperTypeList = [
  {
    id: 'anime',
    get name() {
      return translate('Anime');
    },
  },
  {
    id: 'daily',
    get name() {
      return translate('Daily');
    },
  },
  {
    id: 'standard',
    get name() {
      return translate('Standard');
    },
  },
];

type NewspaperTypeFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, string, string>,
  'tagList'
>;

function NewspaperTypeFilterBuilderRowValue<T>(
  props: NewspaperTypeFilterBuilderRowValueProps<T>
) {
  return <FilterBuilderRowValue tagList={newspaperTypeList} {...props} />;
}

export default NewspaperTypeFilterBuilderRowValue;
