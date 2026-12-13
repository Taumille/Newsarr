import { icons } from 'Helpers/Props';
import { NewspaperStatus } from 'Newspaper/Newspaper';
import translate from 'Utilities/String/translate';

export function getNewspaperStatusDetails(status: NewspaperStatus) {
  let statusDetails = {
    icon: icons.SERIES_CONTINUING,
    title: translate('Continuing'),
    message: translate('ContinuingNewspaperDescription'),
  };

  if (status === 'deleted') {
    statusDetails = {
      icon: icons.SERIES_DELETED,
      title: translate('Deleted'),
      message: translate('DeletedNewspaperDescription'),
    };
  } else if (status === 'ended') {
    statusDetails = {
      icon: icons.SERIES_ENDED,
      title: translate('Ended'),
      message: translate('EndedNewspaperDescription'),
    };
  } else if (status === 'upcoming') {
    statusDetails = {
      icon: icons.SERIES_CONTINUING,
      title: translate('Upcoming'),
      message: translate('UpcomingNewspaperDescription'),
    };
  }

  return statusDetails;
}
