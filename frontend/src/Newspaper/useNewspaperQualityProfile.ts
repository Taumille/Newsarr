import { useQualityProfile } from 'Settings/Profiles/Quality/useQualityProfiles';
import Newspaper from './Newspaper';

const useNewspaperQualityProfile = (newspaper: Newspaper | undefined) => {
  return useQualityProfile(newspaper?.qualityProfileId);
};

export default useNewspaperQualityProfile;
