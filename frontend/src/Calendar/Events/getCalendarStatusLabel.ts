import { CalendarStatus } from 'typings/Calendar';
import translate from 'Utilities/String/translate';

const statusTranslationKeys: Record<CalendarStatus, string> = {
  downloaded: 'CalendarLegendIssueDownloadedTooltip',
  downloading: 'CalendarLegendIssueDownloadingTooltip',
  unmonitored: 'CalendarLegendIssueUnmonitoredTooltip',
  onAir: 'CalendarLegendIssueOnAirTooltip',
  missing: 'CalendarLegendIssueMissingTooltip',
  unaired: 'CalendarLegendIssueUnairedTooltip',
};

function getCalendarStatusLabel(status: CalendarStatus) {
  return translate(statusTranslationKeys[status]);
}

export default getCalendarStatusLabel;
