import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import Language from 'Language/Language';
import { usePreferredMetadataLanguage } from 'Language/useLanguages';
import { NewspaperMonitor, NewspaperType } from 'Newspaper/Newspaper';

export interface AddNewspaperOptions {
  rootFolderPath: string;
  language: Language | null;
  monitor: NewspaperMonitor;
  qualityProfileId: number;
  newspaperType: NewspaperType;
  seasonFolder: boolean;
  searchForMissingIssues: boolean;
  searchForCutoffUnmetIssues: boolean;
  tags: number[];
}

const { useOptions, useOption, setOption } =
  createOptionsStore<AddNewspaperOptions>('add_newspaper_options', () => {
    return {
      rootFolderPath: '',
      language: null,
      monitor: 'all',
      qualityProfileId: 0,
      newspaperType: 'standard',
      seasonFolder: true,
      searchForMissingIssues: false,
      searchForCutoffUnmetIssues: false,
      tags: [],
    };
  });

export const useAddNewspaperOptions = useOptions;
export const useAddNewspaperOption = useOption;
export const setAddNewspaperOption = setOption;

export const useAddNewspaperLanguage = () => {
  const language = useAddNewspaperOption('language');
  const preferredLanguage = usePreferredMetadataLanguage();

  return language ?? preferredLanguage;
};
