using System;
using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.History
{
    public class IssueHistory : ModelBase
    {
        public const string DOWNLOAD_CLIENT = "downloadClient";
        public const string SERIES_MATCH_TYPE = "newspaperMatchType";
        public const string RELEASE_SOURCE = "releaseSource";
        public const string RELEASE_GROUP = "releaseGroup";
        public const string SIZE = "size";
        public const string INDEXER = "indexer";

        public IssueHistory()
        {
            Data = new Dictionary<string, string>();
        }

        public int IssueId { get; set; }
        public int NewspaperId { get; set; }
        public string SourceTitle { get; set; }
        public QualityModel Quality { get; set; }
        public DateTime Date { get; set; }
        public Issue Issue { get; set; }
        public Newspaper Newspaper { get; set; }
        public IssueHistoryEventType EventType { get; set; }
        public Dictionary<string, string> Data { get; set; }
        public List<Language> Languages { get; set; }
        public string DownloadId { get; set; }
    }

    public enum IssueHistoryEventType
    {
        Unknown = 0,
        Grabbed = 1,
        NewspaperFolderImported = 2,
        DownloadFolderImported = 3,
        DownloadFailed = 4,
        IssueFileDeleted = 5,
        IssueFileRenamed = 6,
        DownloadIgnored = 7
    }
}
