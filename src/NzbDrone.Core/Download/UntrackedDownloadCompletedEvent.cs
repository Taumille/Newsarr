using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Download
{
    public class UntrackedDownloadCompletedEvent : IEvent
    {
        public Newspaper Newspaper { get; private set; }
        public List<Issue> Issues { get; private set; }
        public List<IssueFile> IssueFiles { get; private set; }
        public ParsedIssueInfo ParsedIssueInfo { get; private set; }
        public string SourcePath { get; private set; }

        public UntrackedDownloadCompletedEvent(Newspaper newspaper, List<Issue> issues, List<IssueFile> issueFiles, ParsedIssueInfo parsedIssueInfo, string sourcePath)
        {
            Newspaper = newspaper;
            Issues = issues;
            IssueFiles = issueFiles;
            ParsedIssueInfo = parsedIssueInfo;
            SourcePath = sourcePath;
        }
    }
}
