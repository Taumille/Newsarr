import React from 'react';
import Modal from 'Components/Modal/Modal';
import EditNewspaperModalContent, {
  EditNewspaperModalContentProps,
} from './EditNewspaperModalContent';

interface EditNewspaperModalProps extends EditNewspaperModalContentProps {
  isOpen: boolean;
}

function EditNewspaperModal({
  isOpen,
  onModalClose,
  ...otherProps
}: EditNewspaperModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <EditNewspaperModalContent {...otherProps} onModalClose={onModalClose} />
    </Modal>
  );
}

export default EditNewspaperModal;
