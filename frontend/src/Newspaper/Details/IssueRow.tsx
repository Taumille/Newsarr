import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import Popover from 'Components/Tooltip/Popover';
import Tooltip from 'Components/Tooltip/Tooltip';
import IssueFormats from 'Issue/IssueFormats';
import IssueNumber from 'Issue/IssueNumber';
import IssueSearchCell from 'Issue/IssueSearchCell';
import IssueStatus from 'Issue/IssueStatus';
import IssueTitleLink from 'Issue/IssueTitleLink';
import IndexerFlags from 'Issue/IndexerFlags';
import IssueFileLanguages from 'IssueFile/IssueFileLanguages';
import { useIssueFile } from 'IssueFile/IssueFileProvider';
import MediaInfo from 'IssueFile/MediaInfo';
import { icons } from 'Helpers/Props';
import { useSingleNewspaper } from 'Newspaper/useNewspaper';
import MediaInfoModel from 'typings/MediaInfo';
import formatBytes from 'Utilities/Number/formatBytes';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import formatRuntime from 'Utilities/Number/formatRuntime';
import translate from 'Utilities/String/translate';
import styles from './IssueRow.module.css';

interface IssueRowProps {
  id: number;
  newspaperId: number;
  issueFileId?: number;
  monitored: boolean;
  seasonNumber: number;
  issueNumber: number;
  absoluteIssueNumber?: number;
  sceneSeasonNumber?: number;
  sceneIssueNumber?: number;
  sceneAbsoluteIssueNumber?: number;
  airDateUtc?: string;
  runtime?: number;
  finaleType?: string;
  title: string;
  isSaving?: boolean;
  unverifiedSceneNumbering?: boolean;
  // issueFilePath?: string;
  // issueFileRelativePath?: string;
  // issueFileSize?: number;
  // releaseGroup?: string;
  // customFormats?: CustomFormat[];
  // customFormatScore: number;
  // indexerFlags?: number;
  mediaInfo?: MediaInfoModel;
  columns: Column[];
  onMonitorIssuePress: (
    issueId: number,
    value: boolean,
    { shiftKey }: { shiftKey: boolean }
  ) => void;
}

function IssueRow({
  id,
  newspaperId,
  issueFileId,
  monitored,
  seasonNumber,
  issueNumber,
  absoluteIssueNumber,
  sceneSeasonNumber,
  sceneIssueNumber,
  sceneAbsoluteIssueNumber,
  airDateUtc,
  runtime,
  finaleType,
  title,
  unverifiedSceneNumbering,
  isSaving,
  // issueFilePath,
  // issueFileRelativePath,
  // issueFileSize,
  // releaseGroup,
  // customFormats = [],
  // customFormatScore,
  // indexerFlags = 0,
  columns,
  onMonitorIssuePress,
}: IssueRowProps) {
  const {
    title: newspaperTitle,
    useSceneNumbering,
    monitored: newspaperMonitored,
    newspaperType,
    alternateTitles = [],
  } = useSingleNewspaper(newspaperId)!;
  const issueFile = useIssueFile(issueFileId);

  const customFormats = issueFile?.customFormats ?? [];
  const customFormatScore = issueFile?.customFormatScore ?? 0;

  const handleMonitorIssuePress = useCallback(
    (monitored: boolean, options: { shiftKey: boolean }) => {
      onMonitorIssuePress(id, monitored, options);
    },
    [id, onMonitorIssuePress]
  );

  return (
    <TableRow>
      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'monitored') {
          return (
            <TableRowCell key={name} className={styles.monitored}>
              <MonitorToggleButton
                monitored={monitored}
                isDisabled={!newspaperMonitored && !monitored}
                isSaving={isSaving}
                onPress={handleMonitorIssuePress}
              />
            </TableRowCell>
          );
        }

        if (name === 'issueNumber') {
          return (
            <TableRowCell
              key={name}
              className={
                newspaperType === 'anime'
                  ? styles.issueNumberAnime
                  : styles.issueNumber
              }
            >
              <IssueNumber
                seasonNumber={seasonNumber}
                issueNumber={issueNumber}
                absoluteIssueNumber={absoluteIssueNumber}
                useSceneNumbering={useSceneNumbering}
                unverifiedSceneNumbering={unverifiedSceneNumbering}
                newspaperType={newspaperType}
                sceneSeasonNumber={sceneSeasonNumber}
                sceneIssueNumber={sceneIssueNumber}
                sceneAbsoluteIssueNumber={sceneAbsoluteIssueNumber}
                alternateTitles={alternateTitles}
              />
            </TableRowCell>
          );
        }

        if (name === 'title') {
          return (
            <TableRowCell key={name} className={styles.title}>
              <IssueTitleLink
                issueId={id}
                newspaperId={newspaperId}
                issueTitle={title}
                issueEntity="issues"
                finaleType={finaleType}
              />
            </TableRowCell>
          );
        }

        if (name === 'path') {
          return <TableRowCell key={name}>{issueFile?.path}</TableRowCell>;
        }

        if (name === 'relativePath') {
          return (
            <TableRowCell key={name}>{issueFile?.relativePath}</TableRowCell>
          );
        }

        if (name === 'airDateUtc') {
          return <RelativeDateCell key={name} date={airDateUtc} />;
        }

        if (name === 'runtime') {
          return (
            <TableRowCell key={name} className={styles.runtime}>
              {formatRuntime(runtime)}
            </TableRowCell>
          );
        }

        if (name === 'customFormats') {
          return (
            <TableRowCell key={name}>
              <IssueFormats formats={customFormats} />
            </TableRowCell>
          );
        }

        if (name === 'customFormatScore') {
          return (
            <TableRowCell key={name} className={styles.customFormatScore}>
              <Tooltip
                anchor={formatCustomFormatScore(
                  customFormatScore,
                  customFormats.length
                )}
                tooltip={<IssueFormats formats={customFormats} />}
                position="left"
              />
            </TableRowCell>
          );
        }

        if (name === 'languages') {
          return (
            <TableRowCell key={name} className={styles.languages}>
              <IssueFileLanguages issueFileId={issueFileId} />
            </TableRowCell>
          );
        }

        if (name === 'audioInfo') {
          return (
            <TableRowCell key={name} className={styles.audio}>
              <MediaInfo type="audio" issueFileId={issueFileId} />
            </TableRowCell>
          );
        }

        if (name === 'audioLanguages') {
          return (
            <TableRowCell key={name} className={styles.audioLanguages}>
              <MediaInfo type="audioLanguages" issueFileId={issueFileId} />
            </TableRowCell>
          );
        }

        if (name === 'subtitleLanguages') {
          return (
            <TableRowCell key={name} className={styles.subtitles}>
              <MediaInfo type="subtitles" issueFileId={issueFileId} />
            </TableRowCell>
          );
        }

        if (name === 'videoCodec') {
          return (
            <TableRowCell key={name} className={styles.video}>
              <MediaInfo type="video" issueFileId={issueFileId} />
            </TableRowCell>
          );
        }

        if (name === 'videoDynamicRangeType') {
          return (
            <TableRowCell key={name} className={styles.videoDynamicRangeType}>
              <MediaInfo
                type="videoDynamicRangeType"
                issueFileId={issueFileId}
              />
            </TableRowCell>
          );
        }

        if (name === 'size') {
          return (
            <TableRowCell key={name} className={styles.size}>
              {!!issueFile?.size && formatBytes(issueFile?.size)}
            </TableRowCell>
          );
        }

        if (name === 'releaseGroup') {
          return (
            <TableRowCell key={name} className={styles.releaseGroup}>
              {issueFile?.releaseGroup}
            </TableRowCell>
          );
        }

        if (name === 'indexerFlags') {
          return (
            <TableRowCell key={name} className={styles.indexerFlags}>
              {issueFile?.indexerFlags ? (
                <Popover
                  anchor={<Icon name={icons.FLAG} kind="default" />}
                  title={translate('IndexerFlags')}
                  body={
                    <IndexerFlags indexerFlags={issueFile?.indexerFlags} />
                  }
                  position="left"
                />
              ) : null}
            </TableRowCell>
          );
        }

        if (name === 'status') {
          return (
            <TableRowCell key={name} className={styles.status}>
              <IssueStatus issueId={id} issueFileId={issueFileId} />
            </TableRowCell>
          );
        }

        if (name === 'actions') {
          return (
            <IssueSearchCell
              key={name}
              issueId={id}
              issueEntity="issues"
              newspaperId={newspaperId}
              newspaperTitle={newspaperTitle}
              seasonNumber={seasonNumber}
              issueNumber={issueNumber}
              issueTitle={title}
            />
          );
        }

        return null;
      })}
    </TableRow>
  );
}

export default IssueRow;
