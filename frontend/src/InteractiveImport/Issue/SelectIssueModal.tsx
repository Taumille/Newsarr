import React from 'react';
import Modal from 'Components/Modal/Modal';
import SelectIssueModalContent, {
  SelectedIssue,
} from './SelectIssueModalContent';

interface SelectIssueModalProps {
  isOpen: boolean;
  selectedIds: number[] | string[];
  newspaperId?: number;
  selectedDetails?: string;
  isAnime: boolean;
  modalTitle: string;
  onIssuesSelect(selectedIssues: SelectedIssue[]): void;
  onModalClose(): void;
}

function SelectIssueModal(props: SelectIssueModalProps) {
  const {
    isOpen,
    selectedIds,
    newspaperId,
    selectedDetails,
    isAnime,
    modalTitle,
    onIssuesSelect,
    onModalClose,
  } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <SelectIssueModalContent
        selectedIds={selectedIds}
        newspaperId={newspaperId}
        selectedDetails={selectedDetails}
        isAnime={isAnime}
        modalTitle={modalTitle}
        onIssuesSelect={onIssuesSelect}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default SelectIssueModal;
