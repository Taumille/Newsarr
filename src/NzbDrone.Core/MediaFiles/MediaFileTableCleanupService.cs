using System;
using System.Collections.Generic;
using System.IO;
using NLog;
using NzbDrone.Common;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileTableCleanupService
    {
        void Clean(Newspaper newspaper, List<string> filesOnDisk);
    }

    public class MediaFileTableCleanupService : IMediaFileTableCleanupService
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly IIssueService _issueService;
        private readonly Logger _logger;

        public MediaFileTableCleanupService(IMediaFileService mediaFileService,
                                            IIssueService issueService,
                                            Logger logger)
        {
            _mediaFileService = mediaFileService;
            _issueService = issueService;
            _logger = logger;
        }

        public void Clean(Newspaper newspaper, List<string> filesOnDisk)
        {
            var newspaperFiles = _mediaFileService.GetFilesByNewspaper(newspaper.Id);
            var issues = _issueService.GetIssueByNewspaper(newspaper.Id);

            var filesOnDiskKeys = new HashSet<string>(filesOnDisk, PathEqualityComparer.Instance);

            foreach (var newspaperFile in newspaperFiles)
            {
                var issueFile = newspaperFile;
                var issueFilePath = Path.Combine(newspaper.Path, issueFile.RelativePath);

                try
                {
                    if (!filesOnDiskKeys.Contains(issueFilePath))
                    {
                        _logger.Debug("File [{0}] no longer exists on disk, removing from db", issueFilePath);
                        _mediaFileService.Delete(newspaperFile, DeleteMediaFileReason.MissingFromDisk);
                        continue;
                    }

                    if (issues.None(e => e.IssueFileId == issueFile.Id))
                    {
                        _logger.Debug("File [{0}] is not assigned to any issues, removing from db", issueFilePath);
                        _mediaFileService.Delete(issueFile, DeleteMediaFileReason.NoLinkedIssues);
                        continue;
                    }

// var localEpsiode = _parsingService.GetLocalIssue(issueFile.Path, newspaper);
//
//                    if (localEpsiode == null || issues.Count != localEpsiode.Issues.Count)
//                    {
//                        _logger.Debug("File [{0}] parsed issues has changed, removing from db", issueFile.Path);
//                        _mediaFileService.Delete(issueFile);
//                        continue;
//                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unable to cleanup IssueFile in DB: {0}", issueFile.Id);
                }
            }

            foreach (var e in issues)
            {
                var issue = e;

                if (issue.IssueFileId > 0 && newspaperFiles.None(f => f.Id == issue.IssueFileId))
                {
                    issue.IssueFileId = 0;
                    _issueService.UpdateIssue(issue);
                }
            }
        }
    }
}
