import React, { useCallback, useState } from 'react';
import Modal from 'Components/Modal/Modal';
import IssueDetailsTab from 'Issue/IssueDetailsTab';
import { IssueEntity } from 'Issue/useIssue';
import { sizes } from 'Helpers/Props';
import IssueDetailsModalContent from './IssueDetailsModalContent';

interface IssueDetailsModalProps {
  isOpen: boolean;
  issueId: number;
  issueEntity: IssueEntity;
  newspaperId: number;
  issueTitle: string;
  isSaving?: boolean;
  selectedTab?: IssueDetailsTab;
  startInteractiveSearch?: boolean;
  onModalClose(): void;
}

function IssueDetailsModal(props: IssueDetailsModalProps) {
  const { selectedTab, isOpen, onModalClose, ...otherProps } = props;

  const [closeOnBackgroundClick, setCloseOnBackgroundClick] = useState(
    selectedTab !== 'search'
  );

  const handleTabChange = useCallback(
    (isSearch: boolean) => {
      setCloseOnBackgroundClick(!isSearch);
    },
    [setCloseOnBackgroundClick]
  );

  return (
    <Modal
      isOpen={isOpen}
      size={sizes.EXTRA_EXTRA_LARGE}
      closeOnBackgroundClick={closeOnBackgroundClick}
      onModalClose={onModalClose}
    >
      <IssueDetailsModalContent
        {...otherProps}
        selectedTab={selectedTab}
        onTabChange={handleTabChange}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default IssueDetailsModal;
