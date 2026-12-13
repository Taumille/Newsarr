import React, { useCallback, useState } from 'react';
import Link from 'Components/Link/Link';
import IssueDetailsModal from 'Issue/IssueDetailsModal';
import { IssueEntity } from 'Issue/useIssue';
import FinaleType from './FinaleType';
import styles from './IssueTitleLink.module.css';

interface IssueTitleLinkProps {
  issueId: number;
  newspaperId: number;
  issueEntity: IssueEntity;
  issueTitle: string;
  finaleType?: string;
}

function IssueTitleLink(props: IssueTitleLinkProps) {
  const { issueTitle, finaleType, ...otherProps } = props;
  const [isDetailsModalOpen, setIsDetailsModalOpen] = useState(false);
  const handleLinkPress = useCallback(() => {
    setIsDetailsModalOpen(true);
  }, [setIsDetailsModalOpen]);
  const handleModalClose = useCallback(() => {
    setIsDetailsModalOpen(false);
  }, [setIsDetailsModalOpen]);

  return (
    <div className={styles.container}>
      <Link className={styles.link} onPress={handleLinkPress}>
        {issueTitle}
      </Link>

      {finaleType ? <FinaleType finaleType={finaleType} /> : null}

      <IssueDetailsModal
        isOpen={isDetailsModalOpen}
        issueTitle={issueTitle}
        {...otherProps}
        onModalClose={handleModalClose}
      />
    </div>
  );
}

export default IssueTitleLink;
