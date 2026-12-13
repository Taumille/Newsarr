import React from 'react';
import getMediaLanguageNames from 'Language/getMediaLanguageNames';
import useLanguageName from 'Language/useLanguageName';
import { useIssueFile } from './IssueFileProvider';

function formatLanguages(
  languages: string[] | undefined,
  getLanguageName: (code: string) => string
) {
  if (!languages) {
    return null;
  }

  const splitLanguages = getMediaLanguageNames(languages, getLanguageName);

  if (splitLanguages.length > 3) {
    return (
      <span title={splitLanguages.join(', ')}>
        {splitLanguages.slice(0, 2).join(', ')}, {splitLanguages.length - 2}{' '}
        more
      </span>
    );
  }

  return <span>{splitLanguages.join(', ')}</span>;
}

export type MediaInfoType =
  | 'audio'
  | 'audioLanguages'
  | 'subtitles'
  | 'video'
  | 'videoDynamicRangeType';

interface MediaInfoProps {
  issueFileId?: number;
  type: MediaInfoType;
}

function MediaInfo({ issueFileId, type }: MediaInfoProps) {
  const getLanguageName = useLanguageName();
  const issueFile = useIssueFile(issueFileId);

  if (!issueFile?.mediaInfo) {
    return null;
  }

  const {
    audioStreams = [],
    subtitleStreams = [],
    videoCodec,
    videoDynamicRangeType,
  } = issueFile.mediaInfo;

  if (type === 'audio') {
    const [
      { channels: audioChannels, codec: audioCodec } = {
        channels: null,
        codec: null,
      },
    ] = audioStreams;

    return (
      <span>
        {audioCodec ? audioCodec : ''}

        {audioCodec && audioChannels ? ' - ' : ''}

        {audioChannels ? audioChannels.toFixed(1) : ''}
      </span>
    );
  }

  if (type === 'audioLanguages') {
    return formatLanguages(
      audioStreams.map(({ language }) => language),
      getLanguageName
    );
  }

  if (type === 'subtitles') {
    return formatLanguages(
      subtitleStreams.map(({ language }) => language),
      getLanguageName
    );
  }

  if (type === 'video') {
    return <span>{videoCodec}</span>;
  }

  if (type === 'videoDynamicRangeType') {
    return <span>{videoDynamicRangeType}</span>;
  }

  return null;
}

export default MediaInfo;
