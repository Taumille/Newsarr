import React from 'react';
import Modal from 'Components/Modal/Modal';
import NewspaperIndexOverviewOptionsModalContent from './NewspaperIndexOverviewOptionsModalContent';

interface NewspaperIndexOverviewOptionsModalProps {
  isOpen: boolean;
  onModalClose(...args: unknown[]): void;
}

function NewspaperIndexOverviewOptionsModal({
  isOpen,
  onModalClose,
  ...otherProps
}: NewspaperIndexOverviewOptionsModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <NewspaperIndexOverviewOptionsModalContent
        {...otherProps}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default NewspaperIndexOverviewOptionsModal;
