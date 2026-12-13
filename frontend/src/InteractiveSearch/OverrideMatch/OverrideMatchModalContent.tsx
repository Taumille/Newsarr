import React, { useCallback, useEffect, useMemo, useState } from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import DownloadProtocol from 'DownloadClient/DownloadProtocol';
import IssueLanguages from 'Issue/IssueLanguages';
import IssueQuality from 'Issue/IssueQuality';
import usePrevious from 'Helpers/Hooks/usePrevious';
import SelectIssueModal from 'InteractiveImport/Issue/SelectIssueModal';
import { SelectedIssue } from 'InteractiveImport/Issue/SelectIssueModalContent';
import SelectLanguageModal from 'InteractiveImport/Language/SelectLanguageModal';
import SelectQualityModal from 'InteractiveImport/Quality/SelectQualityModal';
import SelectSeasonModal from 'InteractiveImport/Season/SelectSeasonModal';
import SelectNewspaperModal from 'InteractiveImport/Newspaper/SelectNewspaperModal';
import { ReleaseIssue, useGrabRelease } from 'InteractiveSearch/useReleases';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import formatSeasonNumbers from 'Season/formatSeasonNumbers';
import Newspaper from 'Newspaper/Newspaper';
import { useSingleNewspaper } from 'Newspaper/useNewspaper';
import { useEnabledDownloadClients } from 'Settings/DownloadClients/DownloadClients/useDownloadClients';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import SelectDownloadClientModal from './DownloadClient/SelectDownloadClientModal';
import OverrideMatchData from './OverrideMatchData';
import styles from './OverrideMatchModalContent.module.css';

type SelectType =
  | 'select'
  | 'newspaper'
  | 'season'
  | 'issue'
  | 'quality'
  | 'language'
  | 'downloadClient';

export interface OverrideMatchModalContentProps {
  indexerId: number;
  title: string;
  guid: string;
  newspaperId?: number;
  issues: ReleaseIssue[];
  languages: Language[];
  quality: QualityModel;
  protocol: DownloadProtocol;
  isGrabbing: boolean;
  grabError?: string;
  grabRelease: ReturnType<typeof useGrabRelease>['grabRelease'];
  onModalClose(): void;
}

function OverrideMatchModalContent(props: OverrideMatchModalContentProps) {
  const modalTitle = translate('ManualGrab');
  const {
    indexerId,
    title,
    guid,
    protocol,
    isGrabbing,
    grabError,
    grabRelease,
    onModalClose,
  } = props;

  const [newspaperId, setNewspaperId] = useState(props.newspaperId);
  const [seasonNumbers, setSeasonNumbers] = useState(() =>
    [...new Set(props.issues.map((e) => e.seasonNumber))].sort(
      (a, b) => a - b
    )
  );
  const [issues, setIssues] = useState(props.issues);
  const [languages, setLanguages] = useState(props.languages);
  const [quality, setQuality] = useState(props.quality);
  const [downloadClientId, setDownloadClientId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [selectModalOpen, setSelectModalOpen] = useState<SelectType | null>(
    null
  );
  const previousIsGrabbing = usePrevious(isGrabbing);

  const newspaper: Newspaper | undefined = useSingleNewspaper(newspaperId);
  const { data: downloadClients } = useEnabledDownloadClients(protocol);

  const issueInfo = useMemo(() => {
    return issues.map((issue) => {
      return (
        <div key={issue.id}>
          {issue.seasonNumber}x{padNumber(issue.issueNumber, 2)}
          {newspaper?.newspaperType === 'anime' &&
          issue.absoluteIssueNumber != null
            ? ` (${issue.absoluteIssueNumber})`
            : ''}
          {` - ${issue.title}`}
        </div>
      );
    });
  }, [newspaper, issues]);

  const onSelectModalClose = useCallback(() => {
    setSelectModalOpen(null);
  }, [setSelectModalOpen]);

  const onSelectNewspaperPress = useCallback(() => {
    setSelectModalOpen('newspaper');
  }, [setSelectModalOpen]);

  const onNewspaperSelect = useCallback(
    (s: Newspaper) => {
      setNewspaperId(s.id);
      setSeasonNumbers([]);
      setIssues([]);
      setSelectModalOpen(null);
    },
    [setNewspaperId, setSeasonNumbers, setIssues, setSelectModalOpen]
  );

  const onSelectSeasonPress = useCallback(() => {
    setSelectModalOpen('season');
  }, [setSelectModalOpen]);

  const onSeasonsSelect = useCallback(
    (s: number[]) => {
      setSeasonNumbers(s);
      setIssues([]);
      setSelectModalOpen(null);
    },
    [setSeasonNumbers, setIssues, setSelectModalOpen]
  );

  const onSelectIssuePress = useCallback(() => {
    setSelectModalOpen('issue');
  }, [setSelectModalOpen]);

  const onIssuesSelect = useCallback(
    (issueMap: SelectedIssue[]) => {
      setIssues(issueMap[0].issues);
      setSelectModalOpen(null);
    },
    [setIssues, setSelectModalOpen]
  );

  const onSelectQualityPress = useCallback(() => {
    setSelectModalOpen('quality');
  }, [setSelectModalOpen]);

  const onQualitySelect = useCallback(
    (quality: QualityModel) => {
      setQuality(quality);
      setSelectModalOpen(null);
    },
    [setQuality, setSelectModalOpen]
  );

  const onSelectLanguagesPress = useCallback(() => {
    setSelectModalOpen('language');
  }, [setSelectModalOpen]);

  const onLanguagesSelect = useCallback(
    (languages: Language[]) => {
      setLanguages(languages);
      setSelectModalOpen(null);
    },
    [setLanguages, setSelectModalOpen]
  );

  const onSelectDownloadClientPress = useCallback(() => {
    setSelectModalOpen('downloadClient');
  }, [setSelectModalOpen]);

  const onDownloadClientSelect = useCallback(
    (downloadClientId: number) => {
      setDownloadClientId(downloadClientId);
      setSelectModalOpen(null);
    },
    [setDownloadClientId, setSelectModalOpen]
  );

  const onGrabPress = useCallback(() => {
    if (!newspaperId) {
      setError(translate('OverrideGrabNoNewspaper'));
      return;
    } else if (!issues.length) {
      setError(translate('OverrideGrabNoIssue'));
      return;
    } else if (!quality) {
      setError(translate('OverrideGrabNoQuality'));
      return;
    } else if (!languages.length) {
      setError(translate('OverrideGrabNoLanguage'));
      return;
    }

    grabRelease({
      indexerId,
      guid,
      override: {
        newspaperId,
        issueIds: issues.map((e) => e.id),
        quality,
        languages,
        downloadClientId,
      },
    });
  }, [
    indexerId,
    guid,
    newspaperId,
    issues,
    quality,
    languages,
    downloadClientId,
    setError,
    grabRelease,
  ]);

  useEffect(() => {
    if (!isGrabbing && previousIsGrabbing) {
      onModalClose();
    }
  }, [isGrabbing, previousIsGrabbing, onModalClose]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('OverrideGrabModalTitle', { title })}
      </ModalHeader>

      <ModalBody>
        <DescriptionList>
          <DescriptionListItem
            className={styles.item}
            title={translate('NewspaperSingular')}
            data={
              <OverrideMatchData
                value={newspaper?.title}
                onPress={onSelectNewspaperPress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('SeasonNumber')}
            data={
              <OverrideMatchData
                value={
                  seasonNumbers.length > 1
                    ? formatSeasonNumbers(seasonNumbers)
                    : seasonNumbers[0]
                }
                isDisabled={!newspaper}
                onPress={onSelectSeasonPress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('Issues')}
            data={
              <OverrideMatchData
                value={issueInfo}
                isDisabled={!newspaper || !seasonNumbers.length}
                onPress={onSelectIssuePress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('Quality')}
            data={
              <OverrideMatchData
                value={
                  <IssueQuality className={styles.label} quality={quality} />
                }
                onPress={onSelectQualityPress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('Languages')}
            data={
              <OverrideMatchData
                value={
                  <IssueLanguages
                    className={styles.label}
                    languages={languages}
                  />
                }
                onPress={onSelectLanguagesPress}
              />
            }
          />

          {downloadClients.length > 1 ? (
            <DescriptionListItem
              className={styles.item}
              title={translate('DownloadClient')}
              data={
                <OverrideMatchData
                  value={
                    downloadClients.find(
                      (downloadClient) => downloadClient.id === downloadClientId
                    )?.name ?? translate('Default')
                  }
                  onPress={onSelectDownloadClientPress}
                />
              }
            />
          ) : null}
        </DescriptionList>
      </ModalBody>

      <ModalFooter className={styles.footer}>
        <div className={styles.error}>{error || grabError}</div>

        <div className={styles.buttons}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <SpinnerErrorButton
            isSpinning={isGrabbing}
            error={grabError}
            onPress={onGrabPress}
          >
            {translate('GrabRelease')}
          </SpinnerErrorButton>
        </div>
      </ModalFooter>

      <SelectNewspaperModal
        isOpen={selectModalOpen === 'newspaper'}
        modalTitle={modalTitle}
        onNewspaperSelect={onNewspaperSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectSeasonModal
        isOpen={selectModalOpen === 'season'}
        modalTitle={modalTitle}
        newspaperId={newspaperId}
        selectedSeasonNumbers={seasonNumbers}
        onSeasonsSelect={onSeasonsSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectIssueModal
        isOpen={selectModalOpen === 'issue'}
        selectedIds={[guid]}
        newspaperId={newspaperId}
        isAnime={newspaper?.newspaperType === 'anime'}
        seasonNumbers={seasonNumbers}
        selectedDetails={title}
        modalTitle={modalTitle}
        onIssuesSelect={onIssuesSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectQualityModal
        isOpen={selectModalOpen === 'quality'}
        qualityId={quality ? quality.quality.id : 0}
        proper={quality ? quality.revision.version > 1 : false}
        real={quality ? quality.revision.real > 0 : false}
        modalTitle={modalTitle}
        onQualitySelect={onQualitySelect}
        onModalClose={onSelectModalClose}
      />

      <SelectLanguageModal
        isOpen={selectModalOpen === 'language'}
        languageIds={languages ? languages.map((l) => l.id) : []}
        modalTitle={modalTitle}
        onLanguagesSelect={onLanguagesSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectDownloadClientModal
        isOpen={selectModalOpen === 'downloadClient'}
        protocol={protocol}
        modalTitle={modalTitle}
        onDownloadClientSelect={onDownloadClientSelect}
        onModalClose={onSelectModalClose}
      />
    </ModalContent>
  );
}

export default OverrideMatchModalContent;
