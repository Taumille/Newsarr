import React from 'react';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

const releaseTypeList = [
  {
    id: 'unknown',
    get name() {
      return translate('Unknown');
    },
  },
  {
    id: 'singleIssue',
    get name() {
      return translate('SingleIssue');
    },
  },
  {
    id: 'multiIssue',
    get name() {
      return translate('MultiIssue');
    },
  },
  {
    id: 'seasonPack',
    get name() {
      return translate('SeasonPack');
    },
  },
  {
    id: 'multiSeasonPack',
    get name() {
      return translate('MultiSeasonPack');
    },
  },
];

type ReleaseTypeFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, string, string>,
  'tagList'
>;

function ReleaseTypeFilterBuilderRowValue<T>(
  props: ReleaseTypeFilterBuilderRowValueProps<T>
) {
  return <FilterBuilderRowValue tagList={releaseTypeList} {...props} />;
}

export default ReleaseTypeFilterBuilderRowValue;
