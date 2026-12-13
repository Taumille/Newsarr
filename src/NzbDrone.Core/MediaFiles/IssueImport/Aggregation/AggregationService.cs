using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Aggregation
{
    public interface IAggregationService
    {
        LocalIssue Augment(LocalIssue localIssue, DownloadClientItem downloadClientItem);
    }

    public class AggregationService : IAggregationService
    {
        private readonly IEnumerable<IAggregateLocalIssue> _augmenters;
        private readonly IDiskProvider _diskProvider;
        private readonly IVideoFileInfoReader _videoFileInfoReader;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public AggregationService(IEnumerable<IAggregateLocalIssue> augmenters,
                                 IDiskProvider diskProvider,
                                 IVideoFileInfoReader videoFileInfoReader,
                                 IConfigService configService,
                                 Logger logger)
        {
            _augmenters = augmenters.OrderBy(a => a.Order).ToList();
            _diskProvider = diskProvider;
            _videoFileInfoReader = videoFileInfoReader;
            _configService = configService;
            _logger = logger;
        }

        public LocalIssue Augment(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            var isMediaFile = MediaFileExtensions.Extensions.Contains(Path.GetExtension(localIssue.Path));

            if (localIssue.DownloadClientIssueInfo == null &&
                localIssue.FolderIssueInfo == null &&
                localIssue.FileIssueInfo == null)
            {
                if (isMediaFile)
                {
                    throw new AugmentingFailedException("Unable to parse issue info from path: {0}", localIssue.Path);
                }
            }

            localIssue.Size = _diskProvider.GetFileSize(localIssue.Path);
            localIssue.SceneName = localIssue.SceneSource ? SceneNameCalculator.GetSceneName(localIssue) : null;

            if (isMediaFile && (!localIssue.ExistingFile || _configService.EnableMediaInfo))
            {
                localIssue.MediaInfo = _videoFileInfoReader.GetMediaInfo(localIssue.Path);
            }

            foreach (var augmenter in _augmenters)
            {
                try
                {
                    augmenter.Aggregate(localIssue, downloadClientItem);
                }
                catch (Exception ex)
                {
                    var message = $"Unable to augment information for file: '{localIssue.Path}'. Newspaper: {localIssue.Newspaper} Error: {ex.Message}";

                    _logger.Warn(ex, message);
                }
            }

            return localIssue;
        }
    }
}
