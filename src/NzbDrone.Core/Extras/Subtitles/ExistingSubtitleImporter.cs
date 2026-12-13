using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.IssueImport.Aggregation;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Extras.Subtitles
{
    public class ExistingSubtitleImporter : ImportExistingExtraFilesBase<SubtitleFile>
    {
        private readonly IExtraFileService<SubtitleFile> _subtitleFileService;
        private readonly IAggregationService _aggregationService;
        private readonly Logger _logger;

        public ExistingSubtitleImporter(IExtraFileService<SubtitleFile> subtitleFileService,
                                        IAggregationService aggregationService,
                                        Logger logger)
            : base(subtitleFileService)
        {
            _subtitleFileService = subtitleFileService;
            _aggregationService = aggregationService;
            _logger = logger;
        }

        public override int Order => 1;

        public override IEnumerable<ExtraFile> ProcessFiles(Newspaper newspaper, List<string> filesOnDisk, List<string> importedFiles, string fileNameBeforeRename)
        {
            _logger.Debug("Looking for existing subtitle files in {0}", newspaper.Path);

            var subtitleFiles = new List<SubtitleFile>();
            var filterResult = FilterAndClean(newspaper, filesOnDisk, importedFiles, fileNameBeforeRename is not null);

            foreach (var possibleSubtitleFile in filterResult.FilesOnDisk)
            {
                var extension = Path.GetExtension(possibleSubtitleFile);

                if (SubtitleFileExtensions.Extensions.Contains(extension))
                {
                    var localIssue = new LocalIssue
                    {
                        FileIssueInfo = Parser.Parser.ParsePath(possibleSubtitleFile),
                        Newspaper = newspaper,
                        Path = possibleSubtitleFile,
                        FileNameBeforeRename = fileNameBeforeRename
                    };

                    try
                    {
                        _aggregationService.Augment(localIssue, null);
                    }
                    catch (AugmentingFailedException)
                    {
                        _logger.Debug("Unable to parse extra file: {0}", possibleSubtitleFile);
                        continue;
                    }

                    if (localIssue.Issues.Empty())
                    {
                        _logger.Debug("Cannot find related issues for: {0}", possibleSubtitleFile);
                        continue;
                    }

                    if (localIssue.Issues.DistinctBy(e => e.IssueFileId).Count() > 1)
                    {
                        _logger.Debug("Subtitle file: {0} does not match existing files.", possibleSubtitleFile);
                        continue;
                    }

                    var firstIssue = localIssue.Issues.First();

                    var subtitleFile = new SubtitleFile
                                       {
                                           NewspaperId = newspaper.Id,
                                           SeasonNumber = localIssue.SeasonNumber,
                                           IssueFileId = firstIssue.IssueFileId,
                                           RelativePath = newspaper.Path.GetRelativePath(possibleSubtitleFile),
                                           Language = localIssue.SubtitleInfo?.Language ?? Language.Unknown,
                                           LanguageTags = localIssue.SubtitleInfo?.LanguageTags ?? new List<string>(),
                                           Title = localIssue.SubtitleInfo?.Title,
                                           Extension = extension,
                                           Copy = localIssue.SubtitleInfo?.Copy ?? 0
                                       };

                    subtitleFiles.Add(subtitleFile);
                }
            }

            _logger.Info("Found {0} existing subtitle files", subtitleFiles.Count);
            _subtitleFileService.Upsert(subtitleFiles);

            // Return files that were just imported along with files that were
            // previously imported so previously imported files aren't imported twice

            return subtitleFiles.Concat(filterResult.PreviouslyImported);
        }
    }
}
