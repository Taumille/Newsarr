import React from 'react';
import Icon from 'Components/Icon';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

interface NewspaperMovePendingProps {
  className?: string;
  pendingPath: string;
}

function NewspaperMovePending({ className, pendingPath }: NewspaperMovePendingProps) {
  return (
    <Icon
      className={className}
      name={icons.PENDING}
      title={translate('NewspaperMovePending', { path: pendingPath })}
    />
  );
}

export default NewspaperMovePending;
