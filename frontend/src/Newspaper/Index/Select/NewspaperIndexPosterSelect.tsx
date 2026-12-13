import classNames from 'classnames';
import React, { SyntheticEvent, useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import getNewspaperPath from 'Utilities/Newspaper/getNewspaperPath';
import styles from './NewspaperIndexPosterSelect.module.css';

interface NewspaperIndexPosterSelectProps {
  newspaperId: number;
  titleSlug: string;
}

function NewspaperIndexPosterSelect({
  newspaperId,
  titleSlug,
}: NewspaperIndexPosterSelectProps) {
  const { toggleSelected, useIsSelected } = useSelect();
  const isSelected = useIsSelected(newspaperId);

  const onSelectPress = useCallback(
    (event: SyntheticEvent<HTMLElement, PointerEvent>) => {
      if (event.nativeEvent.ctrlKey || event.nativeEvent.metaKey) {
        window.open(
          `${window.Newsarr.urlBase}${getNewspaperPath({
            id: newspaperId,
            titleSlug,
          })}`,
          '_blank'
        );
        return;
      }

      const shiftKey = event.nativeEvent.shiftKey;

      toggleSelected({
        id: newspaperId,
        isSelected: !isSelected,
        shiftKey,
      });
    },
    [newspaperId, titleSlug, isSelected, toggleSelected]
  );

  return (
    <Link className={styles.checkButton} onPress={onSelectPress}>
      <span className={styles.checkContainer}>
        <Icon
          className={classNames(
            styles.icon,
            isSelected ? styles.selected : styles.unselected
          )}
          name={isSelected ? icons.CHECK_CIRCLE : icons.CIRCLE}
          size={20}
        />
      </span>
    </Link>
  );
}

export default NewspaperIndexPosterSelect;
