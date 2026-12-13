import React, { useCallback, useMemo } from 'react';
import Alert from 'Components/Alert';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import FilterMenu from 'Components/Menu/FilterMenu';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageHeading from 'Components/Page/PageHeading';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import PageToolbarSpacer from 'Components/Page/Toolbar/PageToolbarSpacer';
import ToolbarItem from 'Components/Page/Toolbar/ToolbarItem';
import { useCustomFiltersList } from 'Filters/useCustomFilters';
import { align, kinds } from 'Helpers/Props';
import formatBytes from 'Utilities/Number/formatBytes';
import roundNumber from 'Utilities/Number/roundNumber';
import translate from 'Utilities/String/translate';
import BarChart, { BarChartItem } from './Charts/BarChart';
import DoughnutChart, { DoughnutChartItem } from './Charts/DoughnutChart';
import StatisticsFilterModal from './StatisticsFilterModal';
import {
  setStatisticsOption,
  useStatisticsOption,
} from './statisticsOptionsStore';
import StatisticsSummary, { SummaryItem } from './StatisticsSummary';
import useChartColors from './useChartColors';
import useStatistics, { FILTERS } from './useStatistics';
import styles from './Statistics.module.css';

function Statistics() {
  const selectedFilterKey = useStatisticsOption('selectedFilterKey');
  const customFilters = useCustomFiltersList('statistics');
  const colors = useChartColors();

  const { data, isLoading, error } = useStatistics();

  const handleFilterSelect = useCallback((key: string | number) => {
    setStatisticsOption('selectedFilterKey', key);
  }, []);

  const summaryItems = useMemo<SummaryItem[]>(() => {
    if (!data) {
      return [];
    }

    const downloadedPercent = data.totalIssueCount
      ? roundNumber(
          (data.downloadedIssueCount / data.totalIssueCount) * 100
        )
      : 0;

    const wantedIssueCount =
      data.downloadedIssueCount + data.missingIssueCount;
    const completedPercent = wantedIssueCount
      ? roundNumber((data.downloadedIssueCount / wantedIssueCount) * 100)
      : 0;

    const averageSizePerIssue = data.issueFileCount
      ? data.sizeOnDisk / data.issueFileCount
      : 0;

    return [
      {
        label: translate('Newspaper'),
        value: data.newspaperCount.toLocaleString(),
        secondary: `${data.monitoredNewspaperCount.toLocaleString()} ${translate(
          'Monitored'
        )} · ${data.completedNewspaperCount.toLocaleString()} ${translate(
          'Completed'
        )}`,
      },
      {
        label: translate('Seasons'),
        value: data.seasonCount.toLocaleString(),
        secondary: `${data.completedSeasonCount.toLocaleString()} ${translate(
          'Completed'
        )}`,
      },
      {
        label: translate('TotalIssues'),
        value: data.totalIssueCount.toLocaleString(),
        secondary: `${data.monitoredIssueCount.toLocaleString()} ${translate(
          'Monitored'
        )}`,
      },
      {
        label: translate('IssueFiles'),
        value: data.issueFileCount.toLocaleString(),
        secondary: `${downloadedPercent}% ${translate('Downloaded')}`,
      },
      {
        label: translate('MissingIssues'),
        value: data.missingIssueCount.toLocaleString(),
        secondary: `${completedPercent}% ${translate('Completed')}`,
      },
      {
        label: translate('SizeOnDisk'),
        value: formatBytes(data.sizeOnDisk),
        secondary: `${formatBytes(averageSizePerIssue)} ${translate(
          'AverageSizePerIssue'
        )}`,
      },
    ];
  }, [data]);

  const statusItems = useMemo<DoughnutChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return [
      {
        label: translate('Continuing'),
        value: data.continuingNewspaperCount,
        color: colors.successColor,
      },
      {
        label: translate('Ended'),
        value: data.endedNewspaperCount,
        color: colors.bar,
      },
      {
        label: translate('Upcoming'),
        value: data.upcomingNewspaperCount,
        color: colors.warningColor,
      },
      {
        label: translate('Deleted'),
        value: data.deletedNewspaperCount,
        color: colors.dangerColor,
      },
    ];
  }, [colors, data]);

  const typeItems = useMemo<DoughnutChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return [
      {
        label: translate('Standard'),
        value: data.standardNewspaperCount,
        color: colors.bar,
      },
      {
        label: translate('Daily'),
        value: data.dailyNewspaperCount,
        color: colors.warningColor,
      },
      {
        label: translate('Anime'),
        value: data.animeNewspaperCount,
        color: colors.palette[4],
      },
    ];
  }, [colors, data]);

  const issueItems = useMemo<DoughnutChartItem[]>(() => {
    if (!data) {
      return [];
    }

    const otherCount = Math.max(
      0,
      data.totalIssueCount -
        data.downloadedIssueCount -
        data.missingIssueCount -
        data.unairedIssueCount
    );

    return [
      {
        label: translate('Downloaded'),
        value: data.downloadedIssueCount,
        color: colors.successColor,
      },
      {
        label: translate('Missing'),
        value: data.missingIssueCount,
        color: colors.dangerColor,
      },
      {
        label: translate('Unaired'),
        value: data.unairedIssueCount,
        color: colors.palette[6],
      },
      {
        label: translate('Unmonitored'),
        value: otherCount,
        color: colors.grayColor,
      },
    ];
  }, [colors, data]);

  const qualityProfileItems = useMemo<BarChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return data.qualityProfileStatistics.map((profile) => {
      return {
        label: profile.name,
        value: profile.newspaperCount,
        tooltipLines: [
          `${translate(
            'IssueFiles'
          )}: ${profile.issueFileCount.toLocaleString()}`,
          `${translate('SizeOnDisk')}: ${formatBytes(profile.sizeOnDisk)}`,
        ],
      };
    });
  }, [data]);

  const qualityItems = useMemo<BarChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return data.qualityStatistics.map((quality) => {
      return {
        label: quality.quality.name,
        value: quality.issueFileCount,
        tooltipLines: [
          `${translate('SizeOnDisk')}: ${formatBytes(quality.sizeOnDisk)}`,
        ],
      };
    });
  }, [data]);

  const tagItems = useMemo<BarChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return data.tagStatistics.map((tag) => {
      return {
        label: tag.label,
        value: tag.newspaperCount,
        tooltipLines: [
          `${translate(
            'IssueFiles'
          )}: ${tag.issueFileCount.toLocaleString()}`,
          `${translate('SizeOnDisk')}: ${formatBytes(tag.sizeOnDisk)}`,
        ],
      };
    });
  }, [data]);

  return (
    <PageContent title={translate('Statistics')}>
      <PageToolbar>
        <PageToolbarSpacer />

        <ToolbarItem id="filter" pinned={true}>
          <FilterMenu
            alignMenu={align.RIGHT}
            selectedFilterKey={selectedFilterKey}
            filters={FILTERS}
            customFilters={customFilters}
            filterModalConnectorComponent={StatisticsFilterModal}
            onFilterSelect={handleFilterSelect}
          />
        </ToolbarItem>
      </PageToolbar>

      <PageContentBody>
        <PageHeading
          scope={translate('Media')}
          title={translate('Statistics')}
        />

        {isLoading ? <LoadingIndicator /> : null}

        {!isLoading && error ? (
          <Alert kind={kinds.DANGER}>{translate('StatisticsLoadError')}</Alert>
        ) : null}

        {!isLoading && !error && data ? (
          <div className={styles.chartsContainer}>
            <StatisticsSummary items={summaryItems} />

            <div className={styles.charts}>
              <DoughnutChart
                title={translate('NewspaperByStatus')}
                items={statusItems}
              />

              <DoughnutChart
                title={translate('NewspaperType')}
                items={typeItems}
              />

              <DoughnutChart
                title={translate('Issues')}
                items={issueItems}
              />
            </div>

            <div className={styles.charts}>
              <BarChart
                title={translate('QualityProfiles')}
                items={qualityProfileItems}
              />

              <BarChart
                title={translate('IssueQualities')}
                items={qualityItems}
              />

              {tagItems.length ? (
                <BarChart title={translate('NewspaperTags')} items={tagItems} />
              ) : null}
            </div>
          </div>
        ) : null}
      </PageContentBody>
    </PageContent>
  );
}

export default Statistics;
