import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import DeleteNewspaperModalContent, {
  DeleteNewspaperModalContentProps,
} from './DeleteNewspaperModalContent';

interface DeleteNewspaperModalProps extends DeleteNewspaperModalContentProps {
  isOpen: boolean;
}

function DeleteNewspaperModal({
  isOpen,
  onModalClose,
  ...otherProps
}: DeleteNewspaperModalProps) {
  return (
    <Modal isOpen={isOpen} size={sizes.MEDIUM} onModalClose={onModalClose}>
      <DeleteNewspaperModalContent {...otherProps} onModalClose={onModalClose} />
    </Modal>
  );
}

export default DeleteNewspaperModal;
