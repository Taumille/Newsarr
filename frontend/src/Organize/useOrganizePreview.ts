import ModelBase from 'App/ModelBase';
import useApiQuery from 'Helpers/Hooks/useApiQuery';

export interface OrganizePreviewModel extends ModelBase {
  newspaperId: number;
  seasonNumber: number;
  issueNumbers: number[];
  issueFileId: number;
  existingPath: string;
  newPath: string;
}

const DEFAULT_ORGANIZE_PREVIEW: OrganizePreviewModel[] = [];

const useOrganizePreview = (newspaperId: number, seasonNumber?: number) => {
  const queryParams: { newspaperId: number; seasonNumber?: number } = { newspaperId };

  if (seasonNumber != null) {
    queryParams.seasonNumber = seasonNumber;
  }

  const { data, ...result } = useApiQuery<OrganizePreviewModel[]>({
    path: '/rename',
    queryParams,
  });

  return {
    items: data ?? DEFAULT_ORGANIZE_PREVIEW,
    ...result,
  };
};

export default useOrganizePreview;
