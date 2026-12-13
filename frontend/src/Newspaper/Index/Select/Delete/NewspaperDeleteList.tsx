import React from 'react';
import Newspaper from 'Newspaper/Newspaper';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';

interface NewspaperDeleteListStyles {
  pathContainer: string;
  path: string;
  statistics: string;
  deleteFilesMessage: string;
}

interface NewspaperDeleteListProps {
  newspaper: Newspaper[];
  showFileDetails: boolean;
  totalIssueFileCount: number;
  totalSizeOnDisk: number;
  styles: NewspaperDeleteListStyles;
}

function NewspaperDeleteList({
  newspaper,
  showFileDetails,
  totalIssueFileCount,
  totalSizeOnDisk,
  styles,
}: NewspaperDeleteListProps) {
  return (
    <>
      <ul>
        {newspaper.map(({ title, path, statistics = {} }) => {
          const { issueFileCount = 0, sizeOnDisk = 0 } = statistics;

          return (
            <li key={title}>
              <span>{title}</span>

              {showFileDetails ? (
                <span>
                  <span className={styles.pathContainer}>
                    -<span className={styles.path}>{path}</span>
                  </span>

                  {issueFileCount ? (
                    <span className={styles.statistics}>
                      (
                      {translate('DeleteNewspaperFolderIssueCount', {
                        issueFileCount,
                        size: formatBytes(sizeOnDisk),
                      })}
                      )
                    </span>
                  ) : null}
                </span>
              ) : null}
            </li>
          );
        })}
      </ul>

      {showFileDetails && totalIssueFileCount ? (
        <div className={styles.deleteFilesMessage}>
          {translate('DeleteNewspaperFolderIssueCount', {
            issueFileCount: totalIssueFileCount,
            size: formatBytes(totalSizeOnDisk),
          })}
        </div>
      ) : null}
    </>
  );
}

export default NewspaperDeleteList;
