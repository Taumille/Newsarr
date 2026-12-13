using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Plex
{
    public class PlexMetadata : MetadataBase<PlexMetadataSettings>
    {
        private readonly IIssueService _issueService;
        private readonly IMediaFileService _mediaFileService;

        public PlexMetadata(IIssueService issueService, IMediaFileService mediaFileService)
        {
            _issueService = issueService;
            _mediaFileService = mediaFileService;
        }

        public override string Name => "Plex";

        public override MetadataFile FindMetadataFile(Newspaper newspaper, string path)
        {
            var filename = Path.GetFileName(path);

            if (filename == null)
            {
                return null;
            }

            var relativePath = newspaper.Path.GetRelativePath(path);

            if (relativePath == ".plexmatch")
            {
                return new MetadataFile
                {
                    NewspaperId = newspaper.Id,
                    Consumer = GetType().Name,
                    RelativePath = newspaper.Path.GetRelativePath(path),
                    Type = MetadataType.NewspaperMetadata
                };
            }

            return null;
        }

        public override MetadataFileResult NewspaperMetadata(Newspaper newspaper, NewspaperMetadataReason reason)
        {
            if (!Settings.NewspaperPlexMatchFile)
            {
                return null;
            }

            var content = new StringBuilder();

            content.AppendLine($"Title: {newspaper.Title}");
            content.AppendLine($"Year: {newspaper.Year}");
            content.AppendLine($"TvdbId: {newspaper.TvdbId}");
            content.AppendLine($"ImdbId: {newspaper.ImdbId}");

            if (Settings.IssueMappings)
            {
                var issues = _issueService.GetIssueByNewspaper(newspaper.Id);
                var issueFiles = _mediaFileService.GetFilesByNewspaper(newspaper.Id);

                foreach (var issueFile in issueFiles)
                {
                    var issuesInFile = issues.Where(e => e.IssueFileId == issueFile.Id);
                    var issueFormat = $"S{issueFile.SeasonNumber:00}{string.Join("-", issuesInFile.Select(e => $"E{e.IssueNumber:00}"))}";

                    if (issueFile.SeasonNumber == 0)
                    {
                        issueFormat = $"SP{issuesInFile.First().IssueNumber:00}";
                    }

                    content.AppendLine($"Issue: {issueFormat}: {issueFile.RelativePath}");
                }
            }

            return new MetadataFileResult(".plexmatch", content.ToString());
        }

        public override MetadataFileResult IssueMetadata(Newspaper newspaper, IssueFile issueFile)
        {
            return null;
        }

        public override List<ImageFileResult> NewspaperImages(Newspaper newspaper)
        {
            return new List<ImageFileResult>();
        }

        public override List<ImageFileResult> SeasonImages(Newspaper newspaper, Season season)
        {
            return new List<ImageFileResult>();
        }

        public override List<ImageFileResult> IssueImages(Newspaper newspaper, IssueFile issueFile)
        {
            return new List<ImageFileResult>();
        }
    }
}
