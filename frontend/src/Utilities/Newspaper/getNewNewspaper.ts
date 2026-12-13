import Language from 'Language/Language';
import Newspaper, {
  MonitorNewItems,
  NewspaperMonitor,
  NewspaperType,
} from 'Newspaper/Newspaper';

interface NewNewspaperPayload {
  rootFolderPath: string;
  language: Language;
  monitor: NewspaperMonitor;
  monitorNewItems: MonitorNewItems;
  qualityProfileId: number;
  newspaperType: NewspaperType;
  seasonFolder: boolean;
  seasonType: string;
  tags: number[];
  searchForMissingIssues?: boolean;
  searchForCutoffUnmetIssues?: boolean;
}

function getNewNewspaper(newspaper: Newspaper, payload: NewNewspaperPayload) {
  const {
    rootFolderPath,
    monitor,
    monitorNewItems,
    qualityProfileId,
    newspaperType,
    seasonType,
    language,
    seasonFolder,
    tags,
    searchForMissingIssues = false,
    searchForCutoffUnmetIssues = false,
  } = payload;

  const addOptions = {
    monitor,
    searchForMissingIssues,
    searchForCutoffUnmetIssues,
  };

  newspaper.addOptions = addOptions;
  newspaper.monitored = true;
  newspaper.monitorNewItems = monitorNewItems;
  newspaper.qualityProfileId = qualityProfileId;
  newspaper.rootFolderPath = rootFolderPath;
  newspaper.newspaperType = newspaperType;
  newspaper.seasonType = seasonType;
  newspaper.language = language;
  newspaper.seasonFolder = seasonFolder;
  newspaper.tags = tags;

  return newspaper;
}

export default getNewNewspaper;
