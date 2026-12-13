import ModelBase from 'App/ModelBase';
import Issue from 'Issue/Issue';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import Newspaper from 'Newspaper/Newspaper';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';

export interface NewspaperTitleInfo {
  title: string;
  titleWithoutYear: string;
  year: number;
  allTitles: string[];
}

export interface ParsedIssueInfo {
  releaseTitle: string;
  newspaperTitle: string;
  newspaperTitleInfo: NewspaperTitleInfo;
  quality: QualityModel;
  seasonNumbers: number[] | undefined;
  issueNumbers: number[];
  absoluteIssueNumbers: number[];
  specialAbsoluteIssueNumbers: number[];
  languages: Language[];
  fullSeason: boolean;
  isPartialSeason: boolean;
  isMultiSeason: boolean;
  isSeasonExtra: boolean;
  special: boolean;
  releaseHash: string;
  seasonPart: number;
  releaseGroup?: string;
  releaseTokens: string;
  airDate?: string;
  isDaily: boolean;
  isAbsoluteNumbering: boolean;
  isPossibleSpecialIssue: boolean;
  isPossibleSceneSeasonSpecial: boolean;
}

export interface ParseModel extends ModelBase {
  title: string;
  parsedIssueInfo: ParsedIssueInfo;
  newspaper?: Newspaper;
  issues: Issue[];
  languages?: Language[];
  customFormats?: CustomFormat[];
  customFormatScore?: number;
}
