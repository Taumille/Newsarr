import React from 'react';
import Modal from 'Components/Modal/Modal';
import AddNewNewspaperModalContent, {
  AddNewNewspaperModalContentProps,
} from './AddNewNewspaperModalContent';

interface AddNewNewspaperModalProps extends AddNewNewspaperModalContentProps {
  isOpen: boolean;
}

function AddNewNewspaperModal({
  isOpen,
  onModalClose,
  ...otherProps
}: AddNewNewspaperModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <AddNewNewspaperModalContent {...otherProps} onModalClose={onModalClose} />
    </Modal>
  );
}

export default AddNewNewspaperModal;
