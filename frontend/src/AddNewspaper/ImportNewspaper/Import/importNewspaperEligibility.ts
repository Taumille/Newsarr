import type { ImportNewspaperItem } from './importNewspaperStore';

type ImportNewspaperEligibilityItem = Pick<
  ImportNewspaperItem,
  'id' | 'selectedNewspaper'
>;

export type ImportNewspaperEligibility =
  | 'ready'
  | 'unmatched'
  | 'existing'
  | 'duplicate';

export interface ImportNewspaperEligibilityResult {
  eligibilityById: Map<string, ImportNewspaperEligibility>;
  duplicateIdsByTvdbId: Map<number, string[]>;
}

export interface ImportNewspaperSelectionResult {
  importableIds: string[];
  duplicateIdsToDeselect: Set<string>;
}

export function getImportNewspaperSelection(
  { eligibilityById, duplicateIdsByTvdbId }: ImportNewspaperEligibilityResult,
  selectedIds: string[]
): ImportNewspaperSelectionResult {
  const selectedIdSet = new Set(selectedIds);
  const chosenDuplicateIds = new Set<string>();
  const duplicateIdsToDeselect = new Set<string>();

  duplicateIdsByTvdbId.forEach((duplicateIds) => {
    let hasChosenId = false;

    duplicateIds.forEach((duplicateId) => {
      if (!selectedIdSet.has(duplicateId)) {
        return;
      }

      if (hasChosenId) {
        duplicateIdsToDeselect.add(duplicateId);
      } else {
        chosenDuplicateIds.add(duplicateId);
        hasChosenId = true;
      }
    });
  });

  const importableIds = selectedIds.filter((id) => {
    const status = eligibilityById.get(id);

    return status === 'ready' || chosenDuplicateIds.has(id);
  });

  return { importableIds, duplicateIdsToDeselect };
}

export function getImportNewspaperEligibility(
  items: ImportNewspaperEligibilityItem[],
  existingTvdbIds: Set<number>
): ImportNewspaperEligibilityResult {
  const idsByTvdbId = items.reduce<Map<number, string[]>>((ids, item) => {
    const tvdbId = item.selectedNewspaper?.tvdbId;

    if (tvdbId != null) {
      const existingIds = ids.get(tvdbId);

      if (existingIds) {
        existingIds.push(item.id);
      } else {
        ids.set(tvdbId, [item.id]);
      }
    }

    return ids;
  }, new Map());

  const eligibilityById = items.reduce<Map<string, ImportNewspaperEligibility>>(
    (eligibility, item) => {
      const tvdbId = item.selectedNewspaper?.tvdbId;
      let status: ImportNewspaperEligibility = 'unmatched';

      if (tvdbId != null && existingTvdbIds.has(tvdbId)) {
        status = 'existing';
      } else if (tvdbId != null && (idsByTvdbId.get(tvdbId)?.length ?? 0) > 1) {
        status = 'duplicate';
      } else if (tvdbId != null) {
        status = 'ready';
      }

      eligibility.set(item.id, status);

      return eligibility;
    },
    new Map()
  );

  const duplicateIdsByTvdbId = new Map<number, string[]>();

  idsByTvdbId.forEach((ids, tvdbId) => {
    if (ids.length > 1 && !existingTvdbIds.has(tvdbId)) {
      duplicateIdsByTvdbId.set(tvdbId, ids);
    }
  });

  return {
    eligibilityById,
    duplicateIdsByTvdbId,
  };
}
