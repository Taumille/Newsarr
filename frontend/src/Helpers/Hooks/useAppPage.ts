import { useMemo } from 'react';
import { useTranslations } from 'App/useTranslations';
import useCommands from 'Commands/useCommands';
import useCustomFilters from 'Filters/useCustomFilters';
import { useInitializeLanguage } from 'Language/useLanguageName';
import { useLanguages } from 'Language/useLanguages';
import useNewspaper from 'Newspaper/useNewspaper';
import useIndexerFlags from 'Settings/Indexers/useIndexerFlags';
import { useMetadataSourceSettings } from 'Settings/MetadataSource/useMetadataSourceSettings';
import { useQualityProfiles } from 'Settings/Profiles/Quality/useQualityProfiles';
import { useUiSettings } from 'Settings/UI/useUiSettings';
import useSystemStatus from 'System/Status/useSystemStatus';
import useTags from 'Tags/useTags';

const useAppPage = () => {
  useCommands();

  const { isInitialized: isLanguageInitialized } = useInitializeLanguage();

  const { isFetched: isCustomFiltersFetched, error: customFiltersError } =
    useCustomFilters();

  const { isFetched: isNewspaperFetched, error: newspaperError } = useNewspaper();

  const { isFetched: isSystemStatusFetched, error: systemStatusError } =
    useSystemStatus();

  const { isFetched: isTagsFetched, error: tagsError } = useTags();

  const { isFetched: isTranslationsFetched, error: translationsError } =
    useTranslations();

  const { isFetched: isUiSettingsFetched, error: uiSettingsError } =
    useUiSettings();

  const { isFetched: isQualityProfilesFetched, error: qualityProfilesError } =
    useQualityProfiles();

  const { isFetched: isLanguagesFetched, error: languagesError } =
    useLanguages();

  const { isFetched: isIndexerFlagsFetched, error: indexerFlagsError } =
    useIndexerFlags();

  const {
    isFetched: isMetadataSourceSettingsFetched,
    error: metadataSourceSettingsError,
  } = useMetadataSourceSettings();

  const isPopulated =
    isCustomFiltersFetched &&
    isIndexerFlagsFetched &&
    isLanguageInitialized &&
    isNewspaperFetched &&
    isSystemStatusFetched &&
    isTagsFetched &&
    isTranslationsFetched &&
    isUiSettingsFetched &&
    isQualityProfilesFetched &&
    isLanguagesFetched &&
    isMetadataSourceSettingsFetched;

  const { hasError, errors } = useMemo(() => {
    return {
      hasError: !!(
        customFiltersError ||
        newspaperError ||
        uiSettingsError ||
        qualityProfilesError ||
        languagesError ||
        indexerFlagsError ||
        systemStatusError ||
        tagsError ||
        translationsError ||
        metadataSourceSettingsError
      ),
      errors: {
        newspaperError,
        customFiltersError,
        tagsError,
        uiSettingsError,
        qualityProfilesError,
        languagesError,
        indexerFlagsError,
        systemStatusError,
        translationsError,
        metadataSourceSettingsError,
      },
    };
  }, [
    customFiltersError,
    newspaperError,
    uiSettingsError,
    qualityProfilesError,
    languagesError,
    indexerFlagsError,
    systemStatusError,
    tagsError,
    translationsError,
    metadataSourceSettingsError,
  ]);

  const isLocalStorageSupported = useMemo(() => {
    const key = 'newsarrTest';

    try {
      localStorage.setItem(key, key);
      localStorage.removeItem(key);

      return true;
    } catch {
      return false;
    }
  }, []);

  return useMemo(() => {
    return { errors, hasError, isLocalStorageSupported, isPopulated };
  }, [errors, hasError, isLocalStorageSupported, isPopulated]);
};

export default useAppPage;
