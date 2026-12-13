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
  onSavePress,
  onModalClose,
}: EditNewspaperModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <EditNewspaperModalContent
        onSavePress={onSavePress}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default EditNewspaperModal;
