import {
  autoUpdate,
  flip,
  FloatingPortal,
  shift,
  size,
  useDismiss,
  useFloating,
  useInteractions,
} from '@floating-ui/react';
import React, {
  KeyboardEvent,
  MouseEvent,
  useCallback,
  useEffect,
  useId,
  useRef,
  useState,
} from 'react';
import { useLookupNewspaper } from 'AddNewspaper/AddNewNewspaper/useAddNewspaper';
import TextInput from 'Components/Form/TextInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import Link from 'Components/Link/Link';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import useDebounce from 'Helpers/Hooks/useDebounce';
import { icons, kinds } from 'Helpers/Props';
import { usePreferredMetadataLanguage } from 'Language/useLanguages';
import useExistingNewspaper from 'Newspaper/useExistingNewspaper';
import { InputChanged } from 'typings/inputs';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import {
  addToLookupQueue,
  removeFromLookupQueue,
  updateImportNewspaperItem,
  useImportNewspaperItem,
  useIsCurrentItemQueued,
  useIsCurrentLookupQueueItem,
} from '../importNewspaperStore';
import ImportNewspaperSearchResult from './ImportNewspaperSearchResult';
import styles from './ImportNewspaperSelectNewspaper.module.css';

const DROPDOWN_MIN_WIDTH = 360;
const DROPDOWN_VIEWPORT_MARGIN = 12;

function handleResultsMouseDown(event: MouseEvent<HTMLDivElement>) {
  event.preventDefault();
}

interface ImportNewspaperSelectNewspaperProps {
  id: string;
  onInputChange: (input: InputChanged) => void;
  onEditingChange: (isEditing: boolean) => void;
}

function ImportNewspaperSelectNewspaper({
  id,
  onInputChange,
  onEditingChange,
}: ImportNewspaperSelectNewspaperProps) {
  const importNewspaperItem = useImportNewspaperItem(id);
  const { selectedNewspaper, name } = importNewspaperItem ?? {};
  const language = usePreferredMetadataLanguage();
  const existingNewspaper = useExistingNewspaper(selectedNewspaper?.tvdbId);

  const [term, setTerm] = useState(name);
  const [editText, setEditText] = useState('');
  const [isEditing, setIsEditing] = useState(false);
  const [highlightedIndex, setHighlightedIndex] = useState(0);

  const inputRef = useRef<HTMLInputElement>(null);
  const resultsId = useId();

  const query = useDebounce(term, term ? 300 : 0);
  const isCurrentLookupQueueItem = useIsCurrentLookupQueueItem(id);
  const isQueued = useIsCurrentItemQueued(id);

  const { isFetching, isFetched, error, data } = useLookupNewspaper(
    query,
    language,
    isCurrentLookupQueueItem
  );

  const errorMessage = getErrorMessage(error);
  const isLookingUpNewspaper = isFetching || isQueued;
  const isOpen = isEditing && data.length > 0;

  const { refs, context, floatingStyles } = useFloating({
    middleware: [
      flip({ crossAxis: false, mainAxis: true }),
      shift({ padding: DROPDOWN_VIEWPORT_MARGIN }),
      size({
        apply({ rects, elements }) {
          const maxWidth =
            document.documentElement.clientWidth - DROPDOWN_VIEWPORT_MARGIN * 2;

          elements.floating.style.width = `${Math.min(
            Math.max(rects.reference.width, DROPDOWN_MIN_WIDTH),
            maxWidth
          )}px`;
        },
      }),
    ],
    open: isOpen,
    placement: 'bottom-start',
    whileElementsMounted: autoUpdate,
    onOpenChange: (open) => {
      if (!open) {
        setIsEditing(false);
      }
    },
  });

  const dismiss = useDismiss(context);
  const { getReferenceProps, getFloatingProps } = useInteractions([dismiss]);

  const handleFocus = useCallback(() => {
    setEditText(selectedNewspaper?.title ?? name ?? '');
    setIsEditing(true);

    if (!selectedNewspaper) {
      setTerm(name ?? '');
      addToLookupQueue(id);
    }
  }, [id, name, selectedNewspaper]);

  const handleFindNewspaperPress = useCallback(() => {
    setIsEditing(true);
  }, []);

  const handleBlur = useCallback(() => {
    setIsEditing(false);
  }, []);

  const handleInputChange = useCallback(
    ({ value }: InputChanged<string>) => {
      setEditText(value);
      setTerm(value);
      setHighlightedIndex(0);

      if (value) {
        addToLookupQueue(id);
      } else {
        removeFromLookupQueue(id);
      }
    },
    [id]
  );

  const handleNewspaperSelect = useCallback(
    (tvdbId: number) => {
      const nextNewspaper = data.find((item) => item.tvdbId === tvdbId);

      if (!nextNewspaper) {
        return;
      }

      updateImportNewspaperItem({ id, selectedNewspaper: nextNewspaper });
      setIsEditing(false);
      inputRef.current?.blur();

      if (nextNewspaper.newspaperType !== 'standard') {
        onInputChange({ name: 'newspaperType', value: nextNewspaper.newspaperType });
      }
    },
    [id, data, onInputChange]
  );

  const handleKeyDown = useCallback(
    (event: KeyboardEvent<HTMLDivElement>) => {
      if (event.key === 'ArrowDown') {
        event.preventDefault();
        setHighlightedIndex((index) => Math.min(index + 1, data.length - 1));
      } else if (event.key === 'ArrowUp') {
        event.preventDefault();
        setHighlightedIndex((index) => Math.max(index - 1, 0));
      } else if (event.key === 'Enter') {
        const item = data[highlightedIndex];

        if (item) {
          event.preventDefault();
          handleNewspaperSelect(item.tvdbId);
        }
      } else if (event.key === 'Escape') {
        setIsEditing(false);
        inputRef.current?.blur();
      }
    },
    [data, highlightedIndex, handleNewspaperSelect]
  );

  useEffect(() => {
    if (!isFetched) {
      return;
    }

    const canAutoMatch = !isEditing && !selectedNewspaper && query === name;

    updateImportNewspaperItem({
      id,
      hasSearched: true,
      selectedNewspaper: canAutoMatch ? data[0] : selectedNewspaper,
    });

    removeFromLookupQueue(id);
  }, [id, isFetched, data, selectedNewspaper, isEditing, query, name]);

  useEffect(() => {
    onEditingChange(isEditing);

    return () => {
      onEditingChange(false);
    };
  }, [isEditing, onEditingChange]);

  useEffect(() => {
    setTerm(name);
  }, [name]);

  useEffect(() => {
    setHighlightedIndex(0);
  }, [data]);

  useEffect(() => {
    if (isEditing) {
      inputRef.current?.focus();
      inputRef.current?.select();
    }
  }, [isEditing]);

  const activeRowId =
    isOpen && data.length > 0 ? `${resultsId}_${highlightedIndex}` : undefined;

  const hasWarning =
    !!error ||
    (isFetched && !selectedNewspaper) ||
    (!!selectedNewspaper && !!existingNewspaper);

  let warningTitle = translate('Existing');

  if (error) {
    warningTitle = errorMessage;
  } else if (isFetched && !selectedNewspaper) {
    warningTitle = translate('NoMatchFound');
  }

  let newspaperControl: React.ReactNode = null;

  if (isEditing) {
    newspaperControl = (
      <div
        ref={refs.setReference}
        className={styles.field}
        role="combobox"
        aria-expanded={isOpen}
        aria-haspopup="grid"
        aria-controls={isOpen ? resultsId : undefined}
        aria-activedescendant={activeRowId}
        onKeyDown={handleKeyDown}
        {...getReferenceProps()}
      >
        <Icon className={styles.searchIcon} name={icons.SEARCH} />

        <TextInput
          ref={inputRef}
          className={styles.input}
          name={`${id}_newspaper`}
          value={editText}
          placeholder={translate('SearchForNewspaper')}
          onChange={handleInputChange}
          onFocus={handleFocus}
          onBlur={handleBlur}
        />

        <div className={styles.status}>
          {isLookingUpNewspaper ? (
            <LoadingIndicator className={styles.loadingIndicator} size={20} />
          ) : null}

          {!isLookingUpNewspaper && hasWarning ? (
            <Icon
              name={icons.WARNING}
              kind={kinds.WARNING}
              title={warningTitle}
            />
          ) : null}
        </div>
      </div>
    );
  } else if (selectedNewspaper) {
    const { title, year } = selectedNewspaper;
    const hasYearInTitle = title.includes(String(year));

    newspaperControl = (
      <Link
        className={styles.matchedNewspaper}
        title={translate('ChangeMatch')}
        onPress={handleFindNewspaperPress}
      >
        <span className={styles.matchedTitle}>{title}</span>

        {year > 0 && !hasYearInTitle ? (
          <span className={styles.matchedYear}>({year})</span>
        ) : null}

        <Icon className={styles.matchedIcon} name={icons.SEARCH} size={13} />
      </Link>
    );
  } else {
    newspaperControl = (
      <Button kind={kinds.DEFAULT} onPress={handleFindNewspaperPress}>
        {translate('FindNewspaper')}
      </Button>
    );
  }

  return (
    <>
      {newspaperControl}

      {isOpen ? (
        <FloatingPortal id="portal-root">
          <div
            ref={refs.setFloating}
            className={styles.contentContainer}
            style={floatingStyles}
            {...getFloatingProps()}
          >
            <div
              className={styles.results}
              role="grid"
              id={resultsId}
              onMouseDown={handleResultsMouseDown}
            >
              {data.map((item, index) => {
                return (
                  <ImportNewspaperSearchResult
                    key={item.tvdbId}
                    id={`${resultsId}_${index}`}
                    tvdbId={item.tvdbId}
                    title={item.title}
                    year={item.year}
                    network={item.network}
                    isHighlighted={index === highlightedIndex}
                    onPress={handleNewspaperSelect}
                  />
                );
              })}
            </div>
          </div>
        </FloatingPortal>
      ) : null}
    </>
  );
}

export default ImportNewspaperSelectNewspaper;
