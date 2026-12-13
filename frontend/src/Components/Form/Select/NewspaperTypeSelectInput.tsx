import React, { useMemo } from 'react';
import * as newspaperTypes from 'Utilities/Newspaper/newspaperTypes';
import translate from 'Utilities/String/translate';
import EnhancedSelectInput, {
  EnhancedSelectInputProps,
  EnhancedSelectInputValue,
} from './EnhancedSelectInput';
import NewspaperTypeSelectInputOption from './NewspaperTypeSelectInputOption';
import NewspaperTypeSelectInputSelectedValue from './NewspaperTypeSelectInputSelectedValue';

export interface NewspaperTypeSelectInputProps
  extends Omit<
    EnhancedSelectInputProps<EnhancedSelectInputValue<string>, string>,
    'values'
  > {
  includeNoChange?: boolean;
  includeNoChangeDisabled?: boolean;
  includeMixed?: boolean;
}

export interface INewspaperTypeOption {
  key: string;
  value: string;
  format?: string;
  isDisabled?: boolean;
}

const newspaperTypeOptions: INewspaperTypeOption[] = [
  {
    key: newspaperTypes.STANDARD,
    value: 'Standard',
    get format() {
      return translate('StandardIssueTypeFormat', { format: 'S01E05' });
    },
  },
  {
    key: newspaperTypes.DAILY,
    value: 'Daily / Date',
    get format() {
      return translate('DailyIssueTypeFormat', { format: '2020-05-25' });
    },
  },
  {
    key: newspaperTypes.ANIME,
    value: 'Anime / Absolute',
    get format() {
      return translate('AnimeIssueTypeFormat', { format: '005' });
    },
  },
];

function NewspaperTypeSelectInput(props: NewspaperTypeSelectInputProps) {
  const {
    includeNoChange = false,
    includeNoChangeDisabled = true,
    includeMixed = false,
  } = props;

  const values = useMemo(() => {
    const result = [...newspaperTypeOptions];

    if (includeNoChange) {
      result.unshift({
        key: 'noChange',
        value: translate('NoChange'),
        isDisabled: includeNoChangeDisabled,
      });
    }

    if (includeMixed) {
      result.unshift({
        key: 'mixed',
        value: `(${translate('Mixed')})`,
        isDisabled: true,
      });
    }

    return result;
  }, [includeNoChange, includeNoChangeDisabled, includeMixed]);

  return (
    <EnhancedSelectInput
      {...props}
      values={values}
      optionComponent={NewspaperTypeSelectInputOption}
      selectedValueComponent={NewspaperTypeSelectInputSelectedValue}
    />
  );
}

export default NewspaperTypeSelectInput;
