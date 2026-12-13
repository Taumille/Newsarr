import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import { IconName } from 'Components/Icon';
import PageToolbarOverflowMenuItem from 'Components/Page/Toolbar/PageToolbarOverflowMenuItem';

interface NewspaperIndexSelectModeMenuItemProps {
  label: string;
  iconName: IconName;
  isSelectMode: boolean;
  onPress: () => void;
}

function NewspaperIndexSelectModeMenuItem(
  props: NewspaperIndexSelectModeMenuItemProps
) {
  const { label, iconName, isSelectMode, onPress } = props;
  const { unselectAll } = useSelect();

  const onPressWrapper = useCallback(() => {
    if (isSelectMode) {
      unselectAll();
    }

    onPress();
  }, [isSelectMode, onPress, unselectAll]);

  return (
    <PageToolbarOverflowMenuItem
      label={label}
      iconName={iconName}
      onPress={onPressWrapper}
    />
  );
}

export default NewspaperIndexSelectModeMenuItem;
