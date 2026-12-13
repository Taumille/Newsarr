import ModelBase from 'App/ModelBase';
import Newspaper from 'Newspaper/Newspaper';

interface Issue extends ModelBase {
  newspaperId: number;
  tvdbId: number;
  issueFileId: number;
  seasonNumber: number;
  issueNumber: number;
  airDate: string;
  airDateUtc?: string;
  lastSearchTime?: string;
  runtime: number;
  absoluteIssueNumber?: number;
  sceneSeasonNumber?: number;
  sceneIssueNumber?: number;
  sceneAbsoluteIssueNumber?: number;
  overview: string;
  title: string;
  issueFile?: object;
  hasFile: boolean;
  monitored: boolean;
  grabbed?: boolean;
  unverifiedSceneNumbering: boolean;
  newspaper?: Newspaper;
  finaleType?: string;
}

export default Issue;
