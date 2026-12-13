import React from 'react';
import Modal from 'Components/Modal/Modal';
import OrganizeNewspaperModalContent, {
  OrganizeNewspaperModalContentProps,
} from './OrganizeNewspaperModalContent';

interface OrganizeNewspaperModalProps extends OrganizeNewspaperModalContentProps {
  isOpen: boolean;
}

function OrganizeNewspaperModal(props: OrganizeNewspaperModalProps) {
  const { isOpen, onModalClose, ...otherProps } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <OrganizeNewspaperModalContent {...otherProps} onModalClose={onModalClose} />
    </Modal>
  );
}

export default OrganizeNewspaperModal;
