import React from 'react';
import HintedSelectInputSelectedValue from './HintedSelectInputSelectedValue';
import { INewspaperTypeOption } from './NewspaperTypeSelectInput';

interface NewspaperTypeSelectInputOptionProps {
  selectedValue: string;
  values: INewspaperTypeOption[];
  format: string;
}

function NewspaperTypeSelectInputSelectedValue(
  props: NewspaperTypeSelectInputOptionProps
) {
  const { selectedValue, values, ...otherProps } = props;
  const format = values.find((v) => v.key === selectedValue)?.format;

  return (
    <HintedSelectInputSelectedValue
      {...otherProps}
      selectedValue={selectedValue}
      values={values}
      hint={format}
    />
  );
}

export default NewspaperTypeSelectInputSelectedValue;
