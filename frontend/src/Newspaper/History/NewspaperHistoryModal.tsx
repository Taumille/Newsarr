import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import NewspaperHistoryModalContent, {
  NewspaperHistoryModalContentProps,
} from './NewspaperHistoryModalContent';

interface NewspaperHistoryModalProps extends NewspaperHistoryModalContentProps {
  isOpen: boolean;
}

function NewspaperHistoryModal({
  isOpen,
  onModalClose,
  ...otherProps
}: NewspaperHistoryModalProps) {
  return (
    <Modal
      isOpen={isOpen}
      size={sizes.EXTRA_EXTRA_LARGE}
      onModalClose={onModalClose}
    >
      <NewspaperHistoryModalContent {...otherProps} onModalClose={onModalClose} />
    </Modal>
  );
}

export default NewspaperHistoryModal;
