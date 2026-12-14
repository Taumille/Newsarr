import ModelBase from 'App/ModelBase';
import ReleaseType from 'InteractiveImport/ReleaseType';
import Language from 'Language/Language';
import Quality from 'Quality/Quality';

export type NewspaperType = 'anime' | 'daily' | 'standard';
export type NewspaperMonitor =
  | 'all'
  | 'future'
  | 'missing'
  | 'existing'
  | 'recent'
  | 'pilot'
  | 'monitorSpecials'
  | 'unmonitorSpecials'
  | 'none';

export type NewspaperStatus = 'continuing' | 'ended' | 'upcoming' | 'deleted';

export type MonitorNewItems = 'all' | 'none';

export type CoverType = 'poster' | 'banner' | 'fanart' | 'season';

export interface Image {
  coverType: CoverType;
  url: string;
  remoteUrl: string;
}

export interface Statistics {
  issueCount: number;
  issueFileCount: number;
  percentOfIssues: number;
  previousAiring?: Date;
  releaseGroups: string[];
  releaseTypes: ReleaseType[];
  issueFileQualities: Quality[];
  sizeOnDisk: number;
  totalIssueCount: number;
  monitoredIssueCount: number;
}

export interface Ratings {
  votes: number;
  value: number;
}

export interface AlternateTitle {
  title: string;
  sceneOrigin: 'unknown' | 'unknown:tvdb' | 'mixed' | 'tvdb';
  comment?: string;
}

export interface NewspaperAddOptions {
  monitor: NewspaperMonitor;
  searchForMissingIssues: boolean;
  searchForCutoffUnmetIssues: boolean;
}

export interface Translation {
  language: Language;
  title: string;
  overview: string;
}

interface Newspaper extends ModelBase {
  added: string;
  alternateTitles: AlternateTitle[];
  certification: string;
  cleanTitle: string;
  ended: boolean;
  firstAired?: string;
  lastAired?: string;
  genres: string[];
  images: Image[];
  imdbId?: string;
  monitored: boolean;
  monitorNewItems: MonitorNewItems;
  network: string;
  originalCountry: string;
  originalLanguage: Language;
  language: Language;
  overview: string;
  path: string;
  pendingPath?: string;
  previousAiring?: string;
  nextAiring?: string;
  qualityProfileId: number;
  ratings?: Ratings;
  rootFolderPath: string;
  runtime: number;
  newspaperType: NewspaperType;
  sortTitle: string;
  statistics?: Statistics;
  status: NewspaperStatus;
  tags: number[];
  title: string;
  originalTitle?: string;
  titleSlug: string;
  tvdbId: number;
  tvMazeId: number;
  tvRageId: number;
  tmdbId: number;
  useSceneNumbering: boolean;
  translations: Translation[];
  year: number;
  addOptions: NewspaperAddOptions;
}

export default Newspaper;
