import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import { SortDirection } from 'Helpers/Props/sortDirections';

interface IssueSelectOptions {
  sortKey: string;
  sortDirection: SortDirection;
}

const { useOptions, useOption, setOptions, setOption, setSort } =
  createOptionsStore<IssueSelectOptions>('issue_selection_options', () => {
    return {
      sortKey: 'issueNumber',
      sortDirection: 'ascending',
    };
  });

export const useIssueSelectionOptions = useOptions;
export const setIssueSelectionOptions = setOptions;
export const useIssueSelectionOption = useOption;
export const setIssueSelectionOption = setOption;
export const setIssueSelectionSort = setSort;
