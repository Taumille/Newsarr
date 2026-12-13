import React, { useMemo } from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import { AlternateTitle } from 'Newspaper/Newspaper';
import translate from 'Utilities/String/translate';
import styles from './SceneInfo.module.css';

interface SceneInfoProps {
  issueNumber?: number;
  sceneIssueNumber?: number;
  sceneAbsoluteIssueNumber?: number;
  alternateTitles: AlternateTitle[];
  newspaperType?: string;
}

function SceneInfo(props: SceneInfoProps) {
  const {
    sceneIssueNumber,
    sceneAbsoluteIssueNumber,
    alternateTitles,
    newspaperType,
  } = props;

  const groupedAlternateTitles = useMemo(() => {
    return Object.values(
      alternateTitles.reduce(
        (
          acc: Record<string, { title: string; comment: string }>,
          alternateTitle
        ) => {
          const item = acc[alternateTitle.title];

          if (item) {
            item.comment = alternateTitle.comment
              ? `${item.comment}/${alternateTitle.comment}`
              : item.comment;
          } else {
            acc[alternateTitle.title] = {
              title: alternateTitle.title,
              comment: alternateTitle.comment ?? '',
            };
          }

          return acc;
        },
        {}
      )
    );
  }, [alternateTitles]);

  return (
    <DescriptionList className={styles.descriptionList}>
      {sceneIssueNumber === undefined ? null : (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Issue')}
          data={sceneIssueNumber}
        />
      )}

      {newspaperType === 'anime' && sceneAbsoluteIssueNumber !== undefined ? (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Absolute')}
          data={sceneAbsoluteIssueNumber}
        />
      ) : null}

      {alternateTitles.length ? (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={
            groupedAlternateTitles.length === 1
              ? translate('Title')
              : translate('Titles')
          }
          data={
            <div>
              {groupedAlternateTitles.map(({ title, comment }) => {
                return (
                  <div key={title}>
                    {title}
                    {comment ? (
                      <span className={styles.comment}> {comment}</span>
                    ) : null}
                  </div>
                );
              })}
            </div>
          }
        />
      ) : null}
    </DescriptionList>
  );
}

export default SceneInfo;
