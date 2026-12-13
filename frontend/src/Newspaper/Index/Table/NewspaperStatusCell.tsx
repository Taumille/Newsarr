import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import StatusIndicator from 'Components/StatusIndicator';
import VirtualTableRowCell from 'Components/Table/Cells/TableRowCell';
import { icons } from 'Helpers/Props';
import { NewspaperStatus } from 'Newspaper/Newspaper';
import { getNewspaperStatusDetails } from 'Newspaper/NewspaperStatus';
import { useToggleNewspaperMonitored } from 'Newspaper/useNewspaper';
import translate from 'Utilities/String/translate';
import styles from './NewspaperStatusCell.module.css';

interface NewspaperStatusCellProps {
  className: string;
  newspaperId: number;
  monitored: boolean;
  status: NewspaperStatus;
  isSelectMode: boolean;
  component?: React.ElementType;
}

function NewspaperStatusCell({
  className,
  newspaperId,
  monitored,
  status,
  isSelectMode,
  component: Component = VirtualTableRowCell,
  ...otherProps
}: NewspaperStatusCellProps) {
  const statusDetails = getNewspaperStatusDetails(status);
  const { toggleNewspaperMonitored, isTogglingNewspaperMonitored } =
    useToggleNewspaperMonitored(newspaperId);

  const onMonitoredPress = useCallback(() => {
    toggleNewspaperMonitored({ monitored: !monitored });
  }, [monitored, toggleNewspaperMonitored]);

  return (
    <Component className={className} {...otherProps}>
      {isSelectMode ? (
        <MonitorToggleButton
          className={styles.statusIcon}
          monitored={monitored}
          isSaving={isTogglingNewspaperMonitored}
          onPress={onMonitoredPress}
        />
      ) : (
        <StatusIndicator
          className={styles.statusIcon}
          label={
            monitored
              ? translate('NewspaperIsMonitored')
              : translate('NewspaperIsUnmonitored')
          }
          title={
            monitored
              ? translate('NewspaperIsMonitored')
              : translate('NewspaperIsUnmonitored')
          }
        >
          <Icon name={icons.MONITORED} filled={monitored} />
        </StatusIndicator>
      )}

      <StatusIndicator
        className={styles.statusIcon}
        label={statusDetails.message}
        title={`${statusDetails.title}: ${statusDetails.message}`}
      >
        <Icon name={statusDetails.icon} />
      </StatusIndicator>
    </Component>
  );
}

export default NewspaperStatusCell;
