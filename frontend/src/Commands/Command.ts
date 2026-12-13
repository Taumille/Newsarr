import ModelBase from 'App/ModelBase';
import { InteractiveImportCommandOptions } from 'InteractiveImport/InteractiveImport';

export type CommandStatus =
  | 'queued'
  | 'started'
  | 'completed'
  | 'failed'
  | 'aborted'
  | 'cancelled'
  | 'orphaned';

export type CommandResult = 'unknown' | 'successful' | 'unsuccessful';
export type CommandPriority = 'low' | 'normal' | 'high';

// Base command body with common properties
export interface BaseCommandBody {
  sendUpdatesToClient: boolean;
  updateScheduledTask: boolean;
  completionMessage: string;
  requiresDiskAccess: boolean;
  isExclusive: boolean;
  isLongRunning: boolean;
  name: string;
  lastExecutionTime: string;
  lastStartTime: string;
  trigger: string;
  suppressMessages: boolean;
}

// Specific command body interfaces
export interface NewspaperCommandBody extends BaseCommandBody {
  newspaperId: number;
}

export interface MultipleNewspaperCommandBody extends BaseCommandBody {
  newspaperIds: number[];
}

export interface SeasonCommandBody extends BaseCommandBody {
  newspaperId: number;
  seasonNumber: number;
}

export interface IssueCommandBody extends BaseCommandBody {
  issueIds: number[];
}

export interface NewspaperIssueCommandBody extends BaseCommandBody {
  newspaperId: number;
  issueIds: number[];
}

export interface RenameFilesCommandBody extends BaseCommandBody {
  newspaperId: number;
  files: number[];
}

export interface MoveNewspaperCommandBody extends BaseCommandBody {
  newspaperId: number;
  destinationPath: string;
}

export interface ManualImportCommandBody extends BaseCommandBody {
  files: Array<{
    path: string;
    newspaperId: number;
    issueIds: number[];
    quality: Record<string, unknown>;
    language: Record<string, unknown>;
    releaseGroup?: string;
  }>;
}

export type CommandBody =
  | NewspaperCommandBody
  | MultipleNewspaperCommandBody
  | SeasonCommandBody
  | IssueCommandBody
  | NewspaperIssueCommandBody
  | RenameFilesCommandBody
  | MoveNewspaperCommandBody
  | ManualImportCommandBody
  | BaseCommandBody;

// Simplified interface for creating new commands
export interface NewCommandBody {
  name: string;
  priority?: CommandPriority;
  newspaperId?: number;
  newspaperIds?: number[];
  seasonNumber?: number;
  issueIds?: number[];
  files?: number[] | InteractiveImportCommandOptions[];
  destinationPath?: string;
  [key: string]: string | number | boolean | number[] | object | undefined;
}

export interface CommandBodyMap {
  RefreshNewspaper: NewspaperCommandBody | MultipleNewspaperCommandBody;
  NewspaperSearch: NewspaperCommandBody;
  SeasonSearch: SeasonCommandBody;
  IssueSearch: IssueCommandBody | NewspaperIssueCommandBody;
  MissingIssueSearch: BaseCommandBody;
  CutoffUnmetIssueSearch: BaseCommandBody;
  RenameFiles: RenameFilesCommandBody;
  RenameNewspaper: MultipleNewspaperCommandBody;
  MoveNewspaper: MoveNewspaperCommandBody;
  ManualImport: ManualImportCommandBody;
  DownloadedIssuesScan: NewspaperCommandBody | BaseCommandBody;
  RssSync: BaseCommandBody;
  ApplicationUpdate: BaseCommandBody;
  Backup: BaseCommandBody;
  ClearBlocklist: BaseCommandBody;
  ClearLog: BaseCommandBody;
  DeleteLogFiles: BaseCommandBody;
  DeleteUpdateLogFiles: BaseCommandBody;
  RefreshMonitoredDownloads: BaseCommandBody;
  ResetApiKey: BaseCommandBody;
  ResetQualityDefinitions: BaseCommandBody;
}

export type CommandBodyForName<T extends keyof CommandBodyMap> =
  CommandBodyMap[T];

interface Command extends ModelBase {
  name: string;
  commandName: string;
  message: string;
  body: CommandBody;
  priority: CommandPriority;
  status: CommandStatus;
  result: CommandResult;
  queued: string;
  started: string;
  ended: string;
  duration: string;
  trigger: string;
  stateChangeTime: string;
  sendUpdatesToClient: boolean;
  updateScheduledTask: boolean;
  lastExecutionTime: string;
}

export default Command;
