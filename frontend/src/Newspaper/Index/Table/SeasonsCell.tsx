import React from 'react';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import Popover from 'Components/Tooltip/Popover';
import SeasonDetails from 'Newspaper/Index/Select/SeasonPass/SeasonDetails';
import { Season } from 'Newspaper/Newspaper';
import translate from 'Utilities/String/translate';
import styles from './SeasonsCell.module.css';

interface NewspaperStatusCellProps {
  className: string;
  newspaperId: number;
  seasonCount: number;
  seasons: Season[];
  isSelectMode: boolean;
}

function SeasonsCell(props: NewspaperStatusCellProps) {
  const {
    className,
    newspaperId,
    seasonCount,
    seasons,
    isSelectMode,
    ...otherProps
  } = props;

  return (
    <VirtualTableRowCell className={className} {...otherProps}>
      {isSelectMode ? (
        <Popover
          className={styles.seasonCount}
          anchor={seasonCount}
          title={translate('SeasonDetails')}
          body={<SeasonDetails newspaperId={newspaperId} seasons={seasons} />}
          position="left"
        />
      ) : (
        seasonCount
      )}
    </VirtualTableRowCell>
  );
}

export default SeasonsCell;
