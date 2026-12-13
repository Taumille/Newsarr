import { useQueryClient } from '@tanstack/react-query';
import React, { useCallback, useMemo, useRef, useState } from 'react';
import { Tab, TabList, TabPanel, Tabs } from 'react-tabs';
import { IssueQueueDetailsProvider } from 'Activity/Queue/Details/QueueDetailsProvider';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalHeader from 'Components/Modal/ModalHeader';
import SpinnerIcon from 'Components/SpinnerIcon';
import Issue from 'Issue/Issue';
import IssueDetailsTab from 'Issue/IssueDetailsTab';
import issueEntities from 'Issue/issueEntities';
import IssueStatusLabel from 'Issue/IssueStatusLabel';
import useIssue, {
  IssueEntity,
  getQueryKey,
  useToggleIssuesMonitored,
} from 'Issue/useIssue';
import { icons, kinds, sizes } from 'Helpers/Props';
import InteractiveSearchFilters from 'InteractiveSearch/InteractiveSearchFilters';
import {
  hasFetchedReleases,
  useClearReleasesOnUnmount,
} from 'InteractiveSearch/useReleases';
import Newspaper from 'Newspaper/Newspaper';
import { useSingleNewspaper } from 'Newspaper/useNewspaper';
import getNewspaperPath from 'Utilities/Newspaper/getNewspaperPath';
import translate from 'Utilities/String/translate';
import IssueHistory from './History/IssueHistory';
import IssueSearch from './Search/IssueSearch';
import SeasonIssueNumber from './SeasonIssueNumber';
import IssueSummary from './Summary/IssueSummary';
import styles from './IssueDetailsModalContent.module.css';

const TABS: IssueDetailsTab[] = ['details', 'history', 'search'];

export interface IssueDetailsModalContentProps {
  issueId: number;
  issueEntity: IssueEntity;
  newspaperId: number;
  issueTitle: string;
  selectedTab?: IssueDetailsTab;
  startInteractiveSearch?: boolean;
  onTabChange(isSearch: boolean): void;
  onModalClose(): void;
}

function IssueDetailsModalContent({
  issueId,
  issueEntity = issueEntities.EPISODES,
  newspaperId,
  issueTitle,
  startInteractiveSearch = false,
  selectedTab = 'details',
  onTabChange,
  onModalClose,
}: IssueDetailsModalContentProps) {
  const [currentlySelectedTab, setCurrentlySelectedTab] = useState(selectedTab);
  const modalBodyRef = useRef<HTMLDivElement>(null);
  const [filter, setFilter] = useState('');

  const queryClient = useQueryClient();

  const [isInteractiveSearchOpen, setIsInteractiveSearchOpen] = useState(
    () =>
      startInteractiveSearch || hasFetchedReleases(queryClient, { issueId })
  );

  const {
    title: newspaperTitle,
    titleSlug,
    monitored: newspaperMonitored,
    newspaperType,
    runtime,
  } = useSingleNewspaper(newspaperId) as Newspaper;

  const issue = useIssue(issueId, issueEntity) as Issue;

  const {
    issueFileId,
    seasonNumber,
    issueNumber,
    absoluteIssueNumber,
    airDate,
    monitored,
  } = issue;

  const { toggleIssuesMonitored, isToggling } = useToggleIssuesMonitored(
    getQueryKey(issueEntity)!
  );

  useClearReleasesOnUnmount({ issueId });

  const handleTabSelect = useCallback(
    (selectedIndex: number) => {
      const tab = TABS[selectedIndex];
      onTabChange(tab === 'search');
      setCurrentlySelectedTab(tab);
    },
    [onTabChange]
  );

  const handleMonitorIssuePress = useCallback(() => {
    toggleIssuesMonitored({
      issueIds: [issueId],
      monitored: !monitored,
    });
  }, [issueId, monitored, toggleIssuesMonitored]);

  const canToggleMonitored = newspaperMonitored || monitored;

  let monitorTitle = translate('ToggleMonitoredNewspaperUnmonitored');

  if (canToggleMonitored) {
    monitorTitle = monitored
      ? translate('ToggleMonitoredToUnmonitored')
      : translate('ToggleUnmonitoredToMonitored');
  }

  const queueIssueIds = useMemo(() => [issueId], [issueId]);

  const searchPayload = useMemo(() => ({ issueId }), [issueId]);

  const handleInteractiveSearchPress = useCallback(() => {
    setIsInteractiveSearchOpen(true);
  }, []);

  const newspaperLink = getNewspaperPath({ id: newspaperId, titleSlug });

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader className={styles.header}>
        <div className={styles.scope}>
          <Link
            className={styles.scopeNewspaper}
            to={newspaperLink}
            onPress={onModalClose}
          >
            {newspaperTitle}
          </Link>

          <span className={styles.scopeSeparator}>/</span>

          <span className={styles.scopeIssue}>
            <SeasonIssueNumber
              seasonNumber={seasonNumber}
              issueNumber={issueNumber}
              absoluteIssueNumber={absoluteIssueNumber}
              airDate={airDate}
              newspaperType={newspaperType}
            />
          </span>
        </div>

        <div className={styles.issueTitle}>{issueTitle}</div>

        <div className={styles.labels}>
          <Link
            className={styles.monitoredToggle}
            title={monitorTitle}
            aria-label={monitorTitle}
            isDisabled={!canToggleMonitored || isToggling}
            onPress={handleMonitorIssuePress}
          >
            <Label
              kind={monitored ? kinds.DEFAULT : kinds.DISABLED}
              size={sizes.MEDIUM}
              dot={false}
              interactive={canToggleMonitored && !isToggling}
            >
              <SpinnerIcon
                name={icons.MONITORED}
                filled={monitored}
                size={12}
                isSpinning={isToggling}
              />
              {monitored ? translate('Monitored') : translate('Unmonitored')}
            </Label>
          </Link>

          <IssueQueueDetailsProvider issueIds={queueIssueIds}>
            <IssueStatusLabel
              issue={issue}
              hasFile={!!issueFileId}
              newspaperMonitored={newspaperMonitored}
              newspaperRuntime={runtime}
            />
          </IssueQueueDetailsProvider>
        </div>
      </ModalHeader>

      <ModalBody ref={modalBodyRef}>
        <Tabs
          className={styles.tabs}
          selectedIndex={TABS.indexOf(currentlySelectedTab)}
          onSelect={handleTabSelect}
        >
          <div className={styles.tabBar}>
            <TabList className={styles.tabList}>
              <Tab
                className={styles.tab}
                selectedClassName={styles.selectedTab}
              >
                {translate('Details')}
              </Tab>

              <Tab
                className={styles.tab}
                selectedClassName={styles.selectedTab}
              >
                {translate('History')}
              </Tab>

              <Tab
                className={styles.tab}
                selectedClassName={styles.selectedTab}
              >
                {translate('Search')}
              </Tab>
            </TabList>

            {currentlySelectedTab === 'search' && isInteractiveSearchOpen ? (
              <InteractiveSearchFilters
                className={styles.tabFilters}
                searchPayload={searchPayload}
                filter={filter}
                onFilterChange={setFilter}
              />
            ) : null}
          </div>

          <TabPanel>
            <div className={styles.tabContent}>
              <IssueSummary
                issueId={issueId}
                issueEntity={issueEntity}
                issueFileId={issueFileId}
                newspaperId={newspaperId}
              />
            </div>
          </TabPanel>

          <TabPanel>
            <div className={styles.tabContent}>
              <IssueHistory issueId={issueId} />
            </div>
          </TabPanel>

          <TabPanel>
            <div
              className={
                isInteractiveSearchOpen ? styles.tabContent : undefined
              }
            >
              <IssueSearch
                issueId={issueId}
                isInteractiveSearchOpen={isInteractiveSearchOpen}
                filter={filter}
                scrollerRef={modalBodyRef}
                onInteractiveSearchPress={handleInteractiveSearchPress}
                onModalClose={onModalClose}
              />
            </div>
          </TabPanel>
        </Tabs>
      </ModalBody>
    </ModalContent>
  );
}

export default IssueDetailsModalContent;
