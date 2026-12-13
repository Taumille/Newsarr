using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUpdateIssueFileService
    {
        void ChangeFileDateForFile(IssueFile issueFile, Newspaper newspaper, List<Issue> issues);
    }

    public class UpdateIssueFileService : IUpdateIssueFileService,
                                            IHandle<NewspaperScannedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IIssueService _issueService;
        private readonly Logger _logger;

        public UpdateIssueFileService(IDiskProvider diskProvider,
                                        IConfigService configService,
                                        IIssueService issueService,
                                        Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _issueService = issueService;
            _logger = logger;
        }

        public void ChangeFileDateForFile(IssueFile issueFile, Newspaper newspaper, List<Issue> issues)
        {
            ChangeFileDate(issueFile, newspaper, issues);
        }

        private bool ChangeFileDate(IssueFile issueFile, Newspaper newspaper, List<Issue> issues)
        {
            var issueFilePath = Path.Combine(newspaper.Path, issueFile.RelativePath);
            var airDateUtc = issues.First().AirDateUtc;

            if (!airDateUtc.HasValue)
            {
                return false;
            }

            return _configService.FileDate switch
            {
                FileDateType.LocalAirDate =>
                    ChangeFileDateToLocalDate(issueFilePath, airDateUtc.Value.ToLocalTime()),

                // Intentionally pass UTC as local per user preference
                FileDateType.UtcAirDate =>
                    ChangeFileDateToLocalDate(
                        issueFilePath,
                        DateTime.SpecifyKind(airDateUtc.Value, DateTimeKind.Local)),

                _ => false,
            };
        }

        private bool ChangeFileDateToLocalDate(string filePath, DateTime localDate)
        {
            // FileGetLastWrite returns UTC; convert to local to compare
            var oldLastWrite = _diskProvider.FileGetLastWrite(filePath).ToLocalTime();

            if (OsInfo.IsNotWindows && localDate.ToUniversalTime() < DateTimeExtensions.EpochTime)
            {
                _logger.Debug("Setting date of file to 1970-01-01 as actual airdate is before that time and will not be set properly");
                localDate = DateTimeExtensions.EpochTime.ToLocalTime();
            }

            if (!DateTime.Equals(localDate.WithoutTicks(), oldLastWrite.WithoutTicks()))
            {
                try
                {
                    // Preserve prior mtime subseconds per https://github.com/Sonarr/Sonarr/issues/7228
                    var mtime = localDate.WithTicksFrom(oldLastWrite);

                    _diskProvider.FileSetLastWriteTime(filePath, mtime);
                    _logger.Debug("Date of file [{0}] changed from '{1}' to '{2}'", filePath, oldLastWrite, mtime);

                    return true;
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to set date of file [" + filePath + "]");
                }
            }

            return false;
        }

        public void Handle(NewspaperScannedEvent message)
        {
            if (_configService.FileDate == FileDateType.None)
            {
                return;
            }

            var issues = _issueService.IssuesWithFiles(message.Newspaper.Id);

            var issueFiles = new List<IssueFile>();
            var updated = new List<IssueFile>();

            foreach (var group in issues.GroupBy(e => e.IssueFileId))
            {
                var issuesInFile = group.Select(e => e).ToList();
                var issueFile = issuesInFile.First().IssueFile;

                issueFiles.Add(issueFile);

                if (ChangeFileDate(issueFile, message.Newspaper, issuesInFile))
                {
                    updated.Add(issueFile);
                }
            }

            if (updated.Any())
            {
                _logger.ProgressDebug("Changed file date for {0} files of {1} in {2}", updated.Count, issueFiles.Count, message.Newspaper.Title);
            }
            else
            {
                _logger.ProgressDebug("No file dates changed for {0}", message.Newspaper.Title);
            }
        }
    }
}
