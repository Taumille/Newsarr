import ModelBase from 'App/ModelBase';
import Issue from 'Issue/Issue';
import Language from 'Language/Language';
import Newspaper from 'Newspaper/Newspaper';
import { QualityModel } from 'Quality/Quality';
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
  issueNumbers: number[];
  absoluteIssueNumbers: number[];
  specialAbsoluteIssueNumbers: number[];
  languages: Language[];
  special: boolean;
  releaseHash: string;
  releaseGroup?: string;
  releaseTokens: string;
  airDate?: string;
  isDaily: boolean;
  isAbsoluteNumbering: boolean;
  isPossibleSpecialIssue: boolean;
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
