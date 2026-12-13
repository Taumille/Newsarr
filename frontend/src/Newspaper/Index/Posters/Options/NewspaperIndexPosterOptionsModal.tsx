import React from 'react';
import Modal from 'Components/Modal/Modal';
import NewspaperIndexPosterOptionsModalContent from './NewspaperIndexPosterOptionsModalContent';

interface NewspaperIndexPosterOptionsModalProps {
  isOpen: boolean;
  onModalClose(...args: unknown[]): unknown;
}

function NewspaperIndexPosterOptionsModal({
  isOpen,
  onModalClose,
}: NewspaperIndexPosterOptionsModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <NewspaperIndexPosterOptionsModalContent onModalClose={onModalClose} />
    </Modal>
  );
}

export default NewspaperIndexPosterOptionsModal;
