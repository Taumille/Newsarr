import { throttle } from 'lodash';
import React, {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import { FixedSizeList as List, ListChildComponentProps } from 'react-window';
import TextInput from 'Components/Form/TextInput';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Scroller from 'Components/Scroller/Scroller';
import Column from 'Components/Table/Column';
import VirtualTableRowButton from 'Components/Table/VirtualTableRowButton';
import { scrollDirections } from 'Helpers/Props';
import Newspaper from 'Newspaper/Newspaper';
import useNewspaper from 'Newspaper/useNewspaper';
import dimensions from 'Styles/Variables/dimensions';
import { InputChanged } from 'typings/inputs';
import sortByProp from 'Utilities/Array/sortByProp';
import translate from 'Utilities/String/translate';
import SelectNewspaperModalTableHeader from './SelectNewspaperModalTableHeader';
import SelectNewspaperRow from './SelectNewspaperRow';
import styles from './SelectNewspaperModalContent.module.css';

const columns = [
  {
    name: 'title',
    label: () => translate('Title'),
    isVisible: true,
  },
  {
    name: 'year',
    label: () => translate('Year'),
    isVisible: true,
  },
  {
    name: 'tvdbId',
    label: () => translate('TvdbId'),
    isVisible: true,
  },
  {
    name: 'imdbId',
    label: () => translate('ImdbId'),
    isVisible: true,
  },
];

const bodyPadding = dimensions.pageContentBodyPadding;

interface SelectNewspaperModalContentProps {
  modalTitle: string;
  onNewspaperSelect(newspaper: Newspaper): void;
  onModalClose(): void;
}

interface RowItemData {
  items: Newspaper[];
  columns: Column[];
  onNewspaperSelect(newspaperId: number): void;
}

function Row({ index, style, data }: ListChildComponentProps<RowItemData>) {
  const { items, onNewspaperSelect } = data;
  const newspaper = index >= items.length ? null : items[index];

  const handlePress = useCallback(() => {
    if (newspaper?.id) {
      onNewspaperSelect(newspaper.id);
    }
  }, [newspaper?.id, onNewspaperSelect]);

  if (newspaper == null) {
    return null;
  }

  return (
    <VirtualTableRowButton
      style={{
        display: 'flex',
        justifyContent: 'space-between',
        ...style,
      }}
      onPress={handlePress}
    >
      <SelectNewspaperRow
        key={newspaper.id}
        title={newspaper.title}
        tvdbId={newspaper.tvdbId}
        imdbId={newspaper.imdbId}
        year={newspaper.year}
      />
    </VirtualTableRowButton>
  );
}

function SelectNewspaperModalContent(props: SelectNewspaperModalContentProps) {
  const { modalTitle, onNewspaperSelect, onModalClose } = props;

  const listRef = useRef<List<RowItemData>>(null);
  const scrollerRef = useRef<HTMLDivElement>(null);
  const { data: allNewspaper = [] } = useNewspaper();
  const [filter, setFilter] = useState('');
  const [size, setSize] = useState({ width: 0, height: 0 });
  const windowHeight = window.innerHeight;

  useEffect(() => {
    const current = scrollerRef?.current as HTMLElement;

    if (current) {
      const width = current.clientWidth;
      const height = current.clientHeight;
      const padding = bodyPadding - 5;

      setSize({
        width: width - padding * 2,
        height: height + padding,
      });
    }
  }, [windowHeight, scrollerRef]);

  useEffect(() => {
    const currentScrollerRef = scrollerRef.current as HTMLElement;
    const currentScrollListener = currentScrollerRef;

    const handleScroll = throttle(() => {
      const { offsetTop = 0 } = currentScrollerRef;
      const scrollTop = currentScrollerRef.scrollTop - offsetTop;

      listRef.current?.scrollTo(scrollTop);
    }, 10);

    currentScrollListener.addEventListener('scroll', handleScroll);

    return () => {
      handleScroll.cancel();

      if (currentScrollListener) {
        currentScrollListener.removeEventListener('scroll', handleScroll);
      }
    };
  }, [listRef, scrollerRef]);

  const onFilterChange = useCallback(
    ({ value }: InputChanged<string>) => {
      setFilter(value);
    },
    [setFilter]
  );

  const onNewspaperSelectWrapper = useCallback(
    (newspaperId: number) => {
      const newspaper = allNewspaper.find((s) => s.id === newspaperId) as Newspaper;

      onNewspaperSelect(newspaper);
    },
    [allNewspaper, onNewspaperSelect]
  );

  const sortedNewspaper = useMemo(
    () => [...allNewspaper].sort(sortByProp('sortTitle')),
    [allNewspaper]
  );

  const items = useMemo(
    () =>
      sortedNewspaper.filter(
        (item) =>
          item.title.toLowerCase().includes(filter.toLowerCase()) ||
          item.tvdbId.toString().includes(filter) ||
          item.imdbId?.includes(filter)
      ),
    [sortedNewspaper, filter]
  );

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{modalTitle} - Select Newspaper</ModalHeader>

      <ModalBody
        className={styles.modalBody}
        scrollDirection={scrollDirections.NONE}
      >
        <TextInput
          className={styles.filterInput}
          placeholder={translate('FilterNewspaperPlaceholder')}
          name="filter"
          value={filter}
          autoFocus={true}
          onChange={onFilterChange}
        />

        <Scroller
          ref={scrollerRef}
          className={styles.scroller}
          autoFocus={false}
        >
          <SelectNewspaperModalTableHeader columns={columns} />
          <List<RowItemData>
            ref={listRef}
            style={{
              width: '100%',
              height: '100%',
              overflow: 'none',
            }}
            width={size.width}
            height={size.height}
            itemCount={items.length}
            itemSize={38}
            itemData={{
              items,
              columns,
              onNewspaperSelect: onNewspaperSelectWrapper,
            }}
          >
            {Row}
          </List>
        </Scroller>
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default SelectNewspaperModalContent;
