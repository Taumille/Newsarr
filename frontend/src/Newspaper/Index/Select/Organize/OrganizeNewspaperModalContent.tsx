import { orderBy } from 'lodash';
import React, { useCallback, useMemo } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { icons, kinds } from 'Helpers/Props';
import Newspaper from 'Newspaper/Newspaper';
import useNewspaper from 'Newspaper/useNewspaper';
import translate from 'Utilities/String/translate';
import styles from './OrganizeNewspaperModalContent.module.css';

export interface OrganizeNewspaperModalContentProps {
  onModalClose: () => void;
}

function OrganizeNewspaperModalContent({
  onModalClose,
}: OrganizeNewspaperModalContentProps) {
  const { data: allNewspaper } = useNewspaper();
  const executeCommand = useExecuteCommand();
  const { useSelectedIds } = useSelect<Newspaper>();
  const newspaperIds = useSelectedIds();

  const newspaperTitles = useMemo(() => {
    const newspaper = newspaperIds.reduce((acc: Newspaper[], id) => {
      const s = allNewspaper.find((s) => s.id === id);

      if (s) {
        acc.push(s);
      }

      return acc;
    }, []);

    const sorted = orderBy(newspaper, ['sortTitle']);

    return sorted.map((s) => s.title);
  }, [allNewspaper, newspaperIds]);

  const onOrganizePress = useCallback(() => {
    executeCommand({
      name: CommandNames.RenameNewspaper,
      newspaperIds,
    });

    onModalClose();
  }, [newspaperIds, onModalClose, executeCommand]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('OrganizeSelectedNewspaperModalHeader')}
      </ModalHeader>

      <ModalBody>
        <p className={styles.intro}>
          {translate('OrganizeSelectedNewspaperModalAlert')}
          <Icon className={styles.renameIcon} name={icons.ORGANIZE} />
        </p>

        <div className={styles.message}>
          {translate('OrganizeSelectedNewspaperModalConfirmation', {
            count: newspaperTitles.length,
          })}
        </div>

        <ul>
          {newspaperTitles.map((title) => {
            return <li key={title}>{title}</li>;
          })}
        </ul>
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <Button kind={kinds.DANGER} onPress={onOrganizePress}>
          {translate('Organize')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default OrganizeNewspaperModalContent;
