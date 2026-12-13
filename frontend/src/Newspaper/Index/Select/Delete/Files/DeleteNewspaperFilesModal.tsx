import React from 'react';
import Modal from 'Components/Modal/Modal';
import DeleteNewspaperModalContent, {
  DeleteNewspaperFilesModalContentProps,
} from './DeleteNewspaperFilesModalContent';

interface DeleteNewspaperFilesModalProps
  extends DeleteNewspaperFilesModalContentProps {
  isOpen: boolean;
}

function DeleteNewspaperFilesModal(props: DeleteNewspaperFilesModalProps) {
  const { isOpen, onModalClose } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <DeleteNewspaperModalContent onModalClose={onModalClose} />
    </Modal>
  );
}

export default DeleteNewspaperFilesModal;
