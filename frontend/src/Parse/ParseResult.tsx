import React from 'react';
import FieldSet from 'Components/FieldSet';
import IssueFormats from 'Issue/IssueFormats';
import NewspaperTitleLink from 'Newspaper/NewspaperTitleLink';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import { ParseModel } from './ParseModel';
import ParseResultItem from './ParseResultItem';
import styles from './ParseResult.module.css';

interface ParseResultProps {
  item: ParseModel;
}

function ParseResult(props: ParseResultProps) {
  const { item } = props;
  const {
    customFormats,
    customFormatScore,
    issues,
    languages,
    parsedIssueInfo,
    newspaper,
  } = item;

  const {
    releaseTitle,
    newspaperTitle,
    newspaperTitleInfo,
    releaseGroup,
    releaseHash,
    seasonNumbers = [],
    issueNumbers,
    absoluteIssueNumbers,
    special,
    fullSeason,
    isMultiSeason,
    isPartialSeason,
    isDaily,
    airDate,
    quality,
  } = parsedIssueInfo;

  const finalLanguages = languages ?? parsedIssueInfo.languages;

  return (
    <div>
      <FieldSet legend={translate('Release')}>
        <ParseResultItem
          title={translate('ReleaseTitle')}
          data={releaseTitle}
        />

        <ParseResultItem title={translate('NewspaperTitle')} data={newspaperTitle} />

        <ParseResultItem
          title={translate('Year')}
          data={newspaperTitleInfo.year > 0 ? newspaperTitleInfo.year : '-'}
        />

        <ParseResultItem
          title={translate('AllTitles')}
          data={
            newspaperTitleInfo.allTitles?.length > 0
              ? newspaperTitleInfo.allTitles.join(', ')
              : '-'
          }
        />

        <ParseResultItem
          title={translate('ReleaseGroup')}
          data={releaseGroup ?? '-'}
        />

        <ParseResultItem
          title={translate('ReleaseHash')}
          data={releaseHash ? releaseHash : '-'}
        />
      </FieldSet>

      <FieldSet legend={translate('IssueInfo')}>
        <div className={styles.container}>
          <div className={styles.column}>
            <ParseResultItem
              title={
                seasonNumbers.length > 1
                  ? translate('SeasonNumbers')
                  : translate('SeasonNumber')
              }
              data={
                seasonNumbers.length === 0 ||
                (seasonNumbers.length === 1 &&
                  seasonNumbers[0] === 0 &&
                  absoluteIssueNumbers.length)
                  ? '-'
                  : seasonNumbers.join(', ')
              }
            />

            <ParseResultItem
              title={translate('IssueNumbers')}
              data={issueNumbers.join(', ') || '-'}
            />

            <ParseResultItem
              title={translate('AbsoluteIssueNumbers')}
              data={
                absoluteIssueNumbers.length
                  ? absoluteIssueNumbers.join(', ')
                  : '-'
              }
            />

            <ParseResultItem
              title={translate('Daily')}
              data={isDaily ? 'True' : 'False'}
            />

            <ParseResultItem
              title={translate('AirDate')}
              data={airDate ?? '-'}
            />
          </div>

          <div className={styles.column}>
            <ParseResultItem
              title={translate('Special')}
              data={special ? translate('True') : translate('False')}
            />

            <ParseResultItem
              title={translate('FullSeason')}
              data={fullSeason ? translate('True') : translate('False')}
            />

            <ParseResultItem
              title={translate('MultiSeason')}
              data={isMultiSeason ? translate('True') : translate('False')}
            />

            <ParseResultItem
              title={translate('PartialSeason')}
              data={isPartialSeason ? translate('True') : translate('False')}
            />
          </div>
        </div>
      </FieldSet>

      <FieldSet legend={translate('Quality')}>
        <div className={styles.container}>
          <div className={styles.column}>
            <ParseResultItem
              title={translate('Quality')}
              data={quality.quality.name}
            />
            <ParseResultItem
              title={translate('Proper')}
              data={
                quality.revision.version > 1 && !quality.revision.isRepack
                  ? translate('True')
                  : '-'
              }
            />

            <ParseResultItem
              title={translate('Repack')}
              data={quality.revision.isRepack ? translate('True') : '-'}
            />
          </div>

          <div className={styles.column}>
            <ParseResultItem
              title={translate('Version')}
              data={
                quality.revision.version > 1 ? quality.revision.version : '-'
              }
            />

            <ParseResultItem
              title={translate('Real')}
              data={quality.revision.real ? translate('True') : '-'}
            />
          </div>
        </div>
      </FieldSet>

      <FieldSet legend={translate('Languages')}>
        <ParseResultItem
          title={translate('Languages')}
          data={finalLanguages.map((l) => l.name).join(', ')}
        />
      </FieldSet>

      <FieldSet legend={translate('Details')}>
        <ParseResultItem
          title={translate('MatchedToNewspaper')}
          data={
            newspaper ? (
              <NewspaperTitleLink
                newspaperId={newspaper.id}
                titleSlug={newspaper.titleSlug}
                title={newspaper.title}
              />
            ) : (
              '-'
            )
          }
        />

        <ParseResultItem
          title={translate('MatchedToSeason')}
          data={
            issues.length
              ? [...new Set(issues.map((e) => e.seasonNumber))].join(', ')
              : '-'
          }
        />

        <ParseResultItem
          title={translate('MatchedToIssues')}
          data={
            issues.length ? (
              <div>
                {issues.map((e) => {
                  return (
                    <div key={e.id}>
                      {e.seasonNumber}x{padNumber(e.issueNumber, 2)}
                      {newspaper?.newspaperType === 'anime' && e.absoluteIssueNumber
                        ? ` (${e.absoluteIssueNumber})`
                        : ''}{' '}
                      {` - ${e.title}`}
                    </div>
                  );
                })}
              </div>
            ) : (
              '-'
            )
          }
        />

        <ParseResultItem
          title={translate('CustomFormats')}
          data={
            customFormats?.length ? (
              <IssueFormats formats={customFormats} />
            ) : (
              '-'
            )
          }
        />

        <ParseResultItem
          title={translate('CustomFormatScore')}
          data={customFormatScore}
        />
      </FieldSet>
    </div>
  );
}

export default ParseResult;
