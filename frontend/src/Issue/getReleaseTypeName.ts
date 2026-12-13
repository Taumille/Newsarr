import ReleaseType from 'InteractiveImport/ReleaseType';
import translate from 'Utilities/String/translate';

export default function getReleaseTypeName(
  releaseType?: ReleaseType
): string | null {
  switch (releaseType) {
    case 'singleIssue':
      return translate('SingleIssue');
    case 'multiIssue':
      return translate('MultiIssue');
    case 'seasonPack':
      return translate('SeasonPack');
    case 'multiSeasonPack':
      return translate('MultiSeasonPack');
    default:
      return translate('Unknown');
  }
}
