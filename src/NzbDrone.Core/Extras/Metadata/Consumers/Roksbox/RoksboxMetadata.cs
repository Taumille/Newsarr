using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Roksbox
{
    public class RoksboxMetadata : MetadataBase<RoksboxMetadataSettings>
    {
        private readonly IMapCoversToLocal _mediaCoverService;
        private readonly IDiskProvider _diskProvider;
        private readonly IReadMetadataXmlRoot _metadataXmlRootReader;
        private readonly Logger _logger;

        public RoksboxMetadata(IMapCoversToLocal mediaCoverService,
                            IDiskProvider diskProvider,
                            IReadMetadataXmlRoot metadataXmlRootReader,
                            Logger logger)
        {
            _mediaCoverService = mediaCoverService;
            _diskProvider = diskProvider;
            _metadataXmlRootReader = metadataXmlRootReader;
            _logger = logger;
        }

        private static readonly Regex SeasonImagesRegex = new Regex(@"^(season (?<season>\d+))|(?<specials>specials)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static List<string> ValidCertification = new List<string> { "G", "NC-17", "PG", "PG-13", "R", "UR", "UNRATED", "NR", "TV-Y", "TV-Y7", "TV-Y7-FV", "TV-G", "TV-PG", "TV-14", "TV-MA" };

        public override string Name => "Roksbox";

        public override string GetFilenameAfterMove(Newspaper newspaper, IssueFile issueFile, MetadataFile metadataFile)
        {
            var issueFilePath = Path.Combine(newspaper.Path, issueFile.RelativePath);

            if (metadataFile.Type == MetadataType.IssueImage)
            {
                return GetIssueImageFilename(issueFilePath);
            }

            if (metadataFile.Type == MetadataType.IssueMetadata)
            {
                return GetIssueMetadataFilename(issueFilePath);
            }

            _logger.Debug("Unknown issue file metadata: {0}", metadataFile.RelativePath);
            return Path.Combine(newspaper.Path, metadataFile.RelativePath);
        }

        public override MetadataFile FindMetadataFile(Newspaper newspaper, string path)
        {
            var filename = Path.GetFileName(path);

            if (filename == null)
            {
                return null;
            }

            var parentdir = Directory.GetParent(path);

            var metadata = new MetadataFile
                           {
                               NewspaperId = newspaper.Id,
                               Consumer = GetType().Name,
                               RelativePath = newspaper.Path.GetRelativePath(path)
                           };

            // Newspaper and season images are both named folder.jpg, only season ones sit in season folders
            if (Path.GetFileNameWithoutExtension(filename).Equals(parentdir.Name, StringComparison.InvariantCultureIgnoreCase))
            {
                var seasonMatch = SeasonImagesRegex.Match(parentdir.Name);

                if (seasonMatch.Success)
                {
                    metadata.Type = MetadataType.SeasonImage;

                    if (seasonMatch.Groups["specials"].Success)
                    {
                        metadata.SeasonNumber = 0;
                    }
                    else
                    {
                        metadata.SeasonNumber = Convert.ToInt32(seasonMatch.Groups["season"].Value);
                    }

                    return metadata;
                }

                metadata.Type = MetadataType.NewspaperImage;
                return metadata;
            }

            var parseResult = Parser.Parser.ParseTitle(filename);

            if (parseResult != null &&
                !parseResult.FullSeason)
            {
                var extension = Path.GetExtension(filename).ToLowerInvariant();

                if (extension == ".xml")
                {
                    if (_metadataXmlRootReader.GetRootElementName(path) != "video")
                    {
                        return null;
                    }

                    metadata.Type = MetadataType.IssueMetadata;
                    return metadata;
                }

                if (extension == ".jpg")
                {
                    if (!Path.GetFileNameWithoutExtension(filename).EndsWith("-thumb") &&
                        !path.GetParentName().Equals("metadata", StringComparison.InvariantCultureIgnoreCase))
                    {
                        metadata.Type = MetadataType.IssueImage;
                        return metadata;
                    }
                }
            }

            return null;
        }

        public override MetadataFileResult NewspaperMetadata(Newspaper newspaper, NewspaperMetadataReason reason)
        {
            // Newspaper metadata is not supported
            return null;
        }

        public override MetadataFileResult IssueMetadata(Newspaper newspaper, IssueFile issueFile)
        {
            if (!Settings.IssueMetadata)
            {
                return null;
            }

            _logger.Debug("Generating Issue Metadata for: {0}", issueFile.RelativePath);

            var xmlResult = string.Empty;
            foreach (var issue in issueFile.Issues.Value)
            {
                var sb = new StringBuilder();
                var xws = new XmlWriterSettings();
                xws.OmitXmlDeclaration = true;
                xws.Indent = false;

                using (var xw = XmlWriter.Create(sb, xws))
                {
                    var doc = new XDocument();

                    var details = new XElement("video");
                    details.Add(new XElement("title", string.Format("{0} - {1}x{2} - {3}", newspaper.Title, issue.SeasonNumber, issue.IssueNumber, issue.Title)));
                    details.Add(new XElement("year", issue.AirDate));
                    details.Add(new XElement("genre", string.Join(" / ", newspaper.Genres)));
                    var actors = string.Join(" , ", newspaper.Actors.ConvertAll(c => c.Name + " - " + c.Character).GetRange(0, Math.Min(3, newspaper.Actors.Count)));
                    details.Add(new XElement("actors", actors));
                    details.Add(new XElement("description", issue.Overview));
                    details.Add(new XElement("length", newspaper.Runtime));

                    if (newspaper.Certification.IsNotNullOrWhiteSpace() &&
                        ValidCertification.Contains(newspaper.Certification.ToUpperInvariant()))
                    {
                        details.Add(new XElement("mpaa", newspaper.Certification.ToUpperInvariant()));
                    }
                    else
                    {
                        details.Add(new XElement("mpaa", "UNRATED"));
                    }

                    doc.Add(details);
                    doc.Save(xw);

                    xmlResult += doc.ToString();
                    xmlResult += Environment.NewLine;
                }
            }

            return new MetadataFileResult(GetIssueMetadataFilename(issueFile.RelativePath), xmlResult.Trim(Environment.NewLine.ToCharArray()));
        }

        public override List<ImageFileResult> NewspaperImages(Newspaper newspaper)
        {
            if (!Settings.NewspaperImages)
            {
                return new List<ImageFileResult>();
            }

            var image = newspaper.Images.SingleOrDefault(c => c.CoverType == MediaCoverTypes.Poster) ?? newspaper.Images.FirstOrDefault();
            if (image == null)
            {
                _logger.Trace("Failed to find suitable Newspaper image for newspaper {0}.", newspaper.Title);
                return new List<ImageFileResult>();
            }

            var source = _mediaCoverService.GetCoverPath(newspaper.Id, image.CoverType);
            var destination = Path.GetFileName(newspaper.Path) + Path.GetExtension(source);

            return new List<ImageFileResult> { new ImageFileResult(destination, source) };
        }

        public override List<ImageFileResult> SeasonImages(Newspaper newspaper, Season season)
        {
            if (!Settings.SeasonImages)
            {
                return new List<ImageFileResult>();
            }

            var seasonFolders = GetSeasonFolders(newspaper);

            if (!seasonFolders.TryGetValue(season.SeasonNumber, out var seasonFolder))
            {
                _logger.Trace("Failed to find season folder for newspaper {0}, season {1}.", newspaper.Title, season.SeasonNumber);
                return new List<ImageFileResult>();
            }

            // Roksbox only supports one season image, so first of all try for poster otherwise just use whatever is first in the collection
            var image = season.Images.SingleOrDefault(c => c.CoverType == MediaCoverTypes.Poster) ?? season.Images.FirstOrDefault();
            if (image == null)
            {
                _logger.Trace("Failed to find suitable season image for newspaper {0}, season {1}.", newspaper.Title, season.SeasonNumber);
                return new List<ImageFileResult>();
            }

            var filename = Path.GetFileName(seasonFolder) + ".jpg";
            var path = newspaper.Path.GetRelativePath(Path.Combine(newspaper.Path, seasonFolder, filename));

            return new List<ImageFileResult> { new ImageFileResult(path, image.RemoteUrl) };
        }

        public override List<ImageFileResult> IssueImages(Newspaper newspaper, IssueFile issueFile)
        {
            if (!Settings.IssueImages)
            {
                return new List<ImageFileResult>();
            }

            var screenshot = issueFile.Issues.Value.First().Images.SingleOrDefault(i => i.CoverType == MediaCoverTypes.Screenshot);

            if (screenshot == null)
            {
                _logger.Trace("Issue screenshot not available");
                return new List<ImageFileResult>();
            }

            return new List<ImageFileResult> { new ImageFileResult(GetIssueImageFilename(issueFile.RelativePath), screenshot.RemoteUrl) };
        }

        private string GetIssueMetadataFilename(string issueFilePath)
        {
            return Path.ChangeExtension(issueFilePath, "xml");
        }

        private string GetIssueImageFilename(string issueFilePath)
        {
            return Path.ChangeExtension(issueFilePath, "jpg");
        }

        private Dictionary<int, string> GetSeasonFolders(Newspaper newspaper)
        {
            var seasonFolderMap = new Dictionary<int, string>();

            foreach (var folder in _diskProvider.GetDirectories(newspaper.Path))
            {
                var directoryinfo = new DirectoryInfo(folder);
                var seasonMatch = SeasonImagesRegex.Match(directoryinfo.Name);

                if (seasonMatch.Success)
                {
                    var seasonNumber = seasonMatch.Groups["season"].Value;

                    if (seasonNumber.Contains("specials"))
                    {
                        seasonFolderMap[0] = folder;
                    }
                    else
                    {
                        if (int.TryParse(seasonNumber, out var matchedSeason))
                        {
                            seasonFolderMap[matchedSeason] = folder;
                        }
                        else
                        {
                            _logger.Debug("Failed to parse season number from {0} for newspaper {1}.", folder, newspaper.Title);
                        }
                    }
                }
                else
                {
                    _logger.Debug("Rejecting folder {0} for newspaper {1}.", Path.GetDirectoryName(folder), newspaper.Title);
                }
            }

            return seasonFolderMap;
        }
    }
}
