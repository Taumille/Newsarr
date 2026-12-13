import { useEffect } from 'react';
import { create } from 'zustand';
import { useShallow } from 'zustand/react/shallow';
import {
  useAddNewspaperLanguage,
  useAddNewspaperOptions,
} from 'AddNewspaper/addNewspaperOptionsStore';
import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import Language from 'Language/Language';
import { UnmappedFolder } from 'RootFolder/useRootFolders';
import Newspaper, { NewspaperMonitor, NewspaperType } from 'Newspaper/Newspaper';

interface ImportNewspaperViewOptions {
  compactRows: boolean;
}

const viewOptions = createOptionsStore<ImportNewspaperViewOptions>(
  'import_newspaper_view_options',
  () => {
    return {
      compactRows: false,
    };
  }
);

export const useImportNewspaperViewOption = viewOptions.useOption;
export const setImportNewspaperViewOption = viewOptions.setOption;

export interface UnamppedFolderItem extends UnmappedFolder {
  id: string;
}

export interface ImportNewspaperItem {
  id: string;
  language: Language;
  monitor: NewspaperMonitor;
  path: string;
  qualityProfileId: number;
  relativePath: string;
  seasonFolder: boolean;
  seasonType: string;
  selectedNewspaper?: Newspaper;
  newspaperType: NewspaperType;
  name: string;
  hasSearched: boolean;
}

interface ImportNewspaperState {
  items: Record<string, ImportNewspaperItem>;
  lookupQueue: string[];
  isProcessing: boolean;
}

const defaultState: ImportNewspaperState = {
  items: {},
  lookupQueue: [],
  isProcessing: false,
};

const importNewspaperStore = create<ImportNewspaperState>()(() => defaultState);

export const useEnsureImportNewspaperItems = (
  unmappedFolders: UnamppedFolderItem[]
) => {
  const { monitor, qualityProfileId, newspaperType, seasonFolder } =
    useAddNewspaperOptions();
  const language = useAddNewspaperLanguage();

  useEffect(() => {
    unmappedFolders.forEach((unmappedFolder) => {
      const existingItem =
        importNewspaperStore.getState().items[unmappedFolder.id];

      if (existingItem) {
        return;
      }

      const newItem: ImportNewspaperItem = {
        ...unmappedFolder,
        language,
        monitor,
        qualityProfileId,
        newspaperType,
        seasonFolder,
        seasonType: 'official',
        hasSearched: false,
      };

      importNewspaperStore.setState((state) => ({
        items: {
          ...state.items,
          [unmappedFolder.id]: newItem,
        },
      }));
    });
  }, [
    unmappedFolders,
    language,
    monitor,
    qualityProfileId,
    newspaperType,
    seasonFolder,
  ]);
};

export const updateImportNewspaperItem = (
  itemData: Partial<ImportNewspaperItem> & Pick<ImportNewspaperItem, 'id'>
) => {
  importNewspaperStore.setState((state) => {
    const existingItem = state.items[itemData.id];

    if (existingItem) {
      return {
        items: {
          ...state.items,
          [itemData.id]: {
            ...existingItem,
            ...itemData,
          },
        },
      };
    }

    return state;
  });
};

export const removeImportNewspaperItemByPath = (path: string) => {
  importNewspaperStore.setState((state) => {
    const item = Object.values(state.items).find((i) => i.path === path);

    if (!item) {
      return state;
    }

    const { [item.id]: removed, ...items } = state.items;

    return { items };
  });
};

export const clearImportNewspaper = () => {
  importNewspaperStore.setState(defaultState);
};

export const startProcessing = () => {
  importNewspaperStore.setState((state) => {
    const items = Object.values(state.items).reduce<string[]>((acc, item) => {
      if (!item.hasSearched) {
        acc.push(item.id);
      }

      return acc;
    }, []);

    return { isProcessing: true, lookupQueue: items };
  });
};

export const stopProcessing = () => {
  importNewspaperStore.setState({ isProcessing: false, lookupQueue: [] });
};

export const addToLookupQueue = (id: string, addToStart = false) => {
  importNewspaperStore.setState((state) => {
    if (state.lookupQueue.includes(id)) {
      return state;
    }

    return {
      lookupQueue: addToStart
        ? [id, ...state.lookupQueue]
        : [...state.lookupQueue, id],
    };
  });
};

export const removeFromLookupQueue = (id: string) => {
  importNewspaperStore.setState((state) => ({
    lookupQueue: state.lookupQueue.filter((queuedId) => queuedId !== id),
  }));
};

export const useIsCurrentLookupQueueItem = (id: string) => {
  return importNewspaperStore((state) => state.lookupQueue[0] === id);
};

export const useIsCurrentItemQueued = (id: string) => {
  return importNewspaperStore((state) => state.lookupQueue.includes(id));
};

export const useHasSearchedItems = () => {
  return importNewspaperStore((state) =>
    Object.values(state.items).some((item) => item.hasSearched)
  );
};

export const useLookupQueueHasItems = () => {
  return importNewspaperStore((state) => state.lookupQueue.length > 0);
};

export const useImportNewspaperItem = (id: string) => {
  return importNewspaperStore((state) => state.items[id]);
};

export const useImportNewspaperItems = () => {
  return importNewspaperStore(useShallow((state) => Object.values(state.items)));
};

export const getImportNewspaperItems = (ids: string[]) => {
  const state = importNewspaperStore.getState();

  return ids.reduce<ImportNewspaperItem[]>((acc, id) => {
    const item = state.items[id];

    if (item != null) {
      acc.push(item);
    }

    return acc;
  }, []);
};
