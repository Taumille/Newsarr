import React from 'react';
import Modal from 'Components/Modal/Modal';
import Newspaper from 'Newspaper/Newspaper';
import SelectNewspaperModalContent from './SelectNewspaperModalContent';

interface SelectNewspaperModalProps {
  isOpen: boolean;
  modalTitle: string;
  onNewspaperSelect(newspaper: Newspaper): void;
  onModalClose(): void;
}

function SelectNewspaperModal(props: SelectNewspaperModalProps) {
  const { isOpen, modalTitle, onNewspaperSelect, onModalClose } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <SelectNewspaperModalContent
        modalTitle={modalTitle}
        onNewspaperSelect={onNewspaperSelect}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default SelectNewspaperModal;
