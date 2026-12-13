import React from 'react';
import Modal from 'Components/Modal/Modal';
import DeleteNewspaperModalContent, {
  DeleteNewspaperModalContentProps,
} from './DeleteNewspaperModalContent';

interface DeleteNewspaperModalProps extends DeleteNewspaperModalContentProps {
  isOpen: boolean;
}

function DeleteNewspaperModal({
  isOpen,
  onDeletePress,
  onModalClose,
}: DeleteNewspaperModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <DeleteNewspaperModalContent
        onDeletePress={onDeletePress}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default DeleteNewspaperModal;
