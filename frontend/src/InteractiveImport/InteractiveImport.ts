import ModelBase from 'App/ModelBase';
import Issue from 'Issue/Issue';
import ReleaseType from 'InteractiveImport/ReleaseType';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import Newspaper from 'Newspaper/Newspaper';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import Rejection from 'typings/Rejection';

export interface InteractiveImportCommandOptions {
  path: string;
  folderName: string;
  newspaperId: number;
  issueIds: number[];
  releaseGroup?: string;
  quality: QualityModel;
  languages: Language[];
  indexerFlags: number;
  releaseType: ReleaseType;
  downloadId?: string;
  issueFileId?: number;
}

interface InteractiveImport extends ModelBase {
  path: string;
  relativePath: string;
  folderName: string;
  name: string;
  size: number;
  releaseGroup: string;
  quality: QualityModel;
  languages: Language[];
  newspaper?: Newspaper;
  seasonNumber: number;
  issues: Issue[];
  qualityWeight: number;
  customFormats: CustomFormat[];
  indexerFlags: number;
  releaseType: ReleaseType;
  rejections: Rejection[];
  issueFileId?: number;
  downloadId?: string;
}

export default InteractiveImport;
