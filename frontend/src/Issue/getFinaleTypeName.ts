import translate from 'Utilities/String/translate';

export default function getFinaleTypeName(finaleType?: string): string | null {
  switch (finaleType) {
    case 'newspaper':
      return translate('NewspaperFinale');
    case 'season':
      return translate('SeasonFinale');
    case 'midseason':
      return translate('MidseasonFinale');
    default:
      return null;
  }
}
