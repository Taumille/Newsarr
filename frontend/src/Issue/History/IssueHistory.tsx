import React from 'react';
import useIssueHistory from 'Activity/History/useIssueHistory';
import Alert from 'Components/Alert';
import Icon from 'Components/Icon';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import Column from 'Components/Table/Column';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import { icons, kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import IssueHistoryRow from './IssueHistoryRow';

const columns: Column[] = [
  {
    name: 'eventType',
    label: '',
    isVisible: true,
  },
  {
    name: 'sourceTitle',
    label: () => translate('SourceTitle'),
    isVisible: true,
  },
  {
    name: 'languages',
    label: () => translate('Languages'),
    isVisible: true,
  },
  {
    name: 'quality',
    label: () => translate('Quality'),
    isVisible: true,
  },
  {
    name: 'customFormats',
    label: () => translate('CustomFormats'),
    isSortable: false,
    isVisible: true,
  },
  {
    name: 'customFormatScore',
    label: React.createElement(Icon, {
      name: icons.SCORE,
      title: () => translate('CustomFormatScore'),
    }),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'date',
    label: () => translate('Date'),
    isVisible: true,
  },
  {
    name: 'actions',
    label: '',
    isVisible: true,
  },
];

interface IssueHistoryProps {
  issueId: number;
}

function IssueHistory({ issueId }: IssueHistoryProps) {
  const { data, isFetching, isFetched, error } = useIssueHistory(issueId);

  const hasItems = !!data.length;

  if (isFetching) {
    return <LoadingIndicator />;
  }

  if (!isFetching && !!error) {
    return (
      <Alert kind={kinds.DANGER}>{translate('IssueHistoryLoadError')}</Alert>
    );
  }

  if (isFetched && !hasItems && !error) {
    return <Alert kind={kinds.INFO}>{translate('NoIssueHistory')}</Alert>;
  }

  if (isFetched && hasItems && !error) {
    return (
      <Table columns={columns}>
        <TableBody>
          {data.map((item) => {
            return <IssueHistoryRow key={item.id} {...item} />;
          })}
        </TableBody>
      </Table>
    );
  }

  return null;
}

export default IssueHistory;
