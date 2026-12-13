import React from 'react';
import { AlternateTitle } from 'Newspaper/Newspaper';
import styles from './NewspaperAlternateTitles.module.css';

interface NewspaperAlternateTitlesProps {
  alternateTitles: AlternateTitle[];
}

function NewspaperAlternateTitles({
  alternateTitles,
}: NewspaperAlternateTitlesProps) {
  return (
    <ul>
      {alternateTitles.map((alternateTitle) => {
        return (
          <li key={alternateTitle.title} className={styles.alternateTitle}>
            {alternateTitle.title}
            {alternateTitle.comment ? (
              <span className={styles.comment}> {alternateTitle.comment}</span>
            ) : null}
          </li>
        );
      })}
    </ul>
  );
}

export default NewspaperAlternateTitles;
