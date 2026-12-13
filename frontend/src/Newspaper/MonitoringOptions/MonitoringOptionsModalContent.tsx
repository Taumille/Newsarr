import React, { useCallback, useEffect, useState } from 'react';
import NewspaperMonitoringOptionsPopoverContent from 'AddNewspaper/NewspaperMonitoringOptionsPopoverContent';
import Alert from 'Components/Alert';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Popover from 'Components/Tooltip/Popover';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import { useUpdateNewspaperMonitor } from 'Newspaper/useNewspaper';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import styles from './MonitoringOptionsModalContent.module.css';

const NO_CHANGE = 'noChange';

export interface MonitoringOptionsModalContentProps {
  newspaperId: number;
  onModalClose: () => void;
}

function MonitoringOptionsModalContent({
  newspaperId,
  onModalClose,
}: MonitoringOptionsModalContentProps) {
  const {
    updateNewspaperMonitor,
    isUpdatingNewspaperMonitor,
    updateNewspaperMonitorError,
  } = useUpdateNewspaperMonitor(true);

  const [monitor, setMonitor] = useState(NO_CHANGE);
  const wasSaving = usePrevious(isUpdatingNewspaperMonitor);

  const handleMonitorChange = useCallback(({ value }: InputChanged<string>) => {
    setMonitor(value);
  }, []);

  const handleSavePress = useCallback(() => {
    if (monitor === NO_CHANGE) {
      return;
    }

    updateNewspaperMonitor({
      newspaper: [
        {
          id: newspaperId,
        },
      ],
      monitoringOptions: { monitor },
    });
  }, [monitor, newspaperId, updateNewspaperMonitor]);

  useEffect(() => {
    if (!isUpdatingNewspaperMonitor && wasSaving && !updateNewspaperMonitorError) {
      onModalClose();
    }
  }, [
    isUpdatingNewspaperMonitor,
    wasSaving,
    updateNewspaperMonitorError,
    onModalClose,
  ]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('MonitorIssues')}</ModalHeader>

      <ModalBody>
        <Alert className={styles.info} kind={kinds.INFO}>
          {translate('MonitorIssuesModalInfo')}
        </Alert>

        <Form>
          <FormRow>
            <FormLabel>
              {translate('Monitoring')}

              <Popover
                anchor={<Icon className={styles.labelIcon} name={icons.INFO} />}
                title={translate('MonitoringOptions')}
                body={<NewspaperMonitoringOptionsPopoverContent />}
                position={tooltipPositions.RIGHT}
              />
            </FormLabel>

            <FormInput
              type="monitorIssuesSelect"
              name="monitor"
              value={monitor}
              includeNoChange={true}
              onChange={handleMonitorChange}
            />
          </FormRow>
        </Form>
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <SpinnerButton
          isSpinning={isUpdatingNewspaperMonitor}
          onPress={handleSavePress}
        >
          {translate('Save')}
        </SpinnerButton>
      </ModalFooter>
    </ModalContent>
  );
}

export default MonitoringOptionsModalContent;
