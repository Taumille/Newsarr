using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using NLog;
using NzbDrone.Common;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Xbmc
{
    public class XbmcMetadata : MetadataBase<XbmcMetadataSettings>
    {
        private readonly Logger _logger;
        private readonly IMapCoversToLocal _mediaCoverService;
        private readonly ITagRepository _tagRepo;
        private readonly IDetectXbmcNfo _detectNfo;
        private readonly IDiskProvider _diskProvider;

        public XbmcMetadata(IDetectXbmcNfo detectNfo,
                            IDiskProvider diskProvider,
                            IMapCoversToLocal mediaCoverService,
                            ITagRepository tagRepo,
                            Logger logger)
        {
            _logger = logger;
            _mediaCoverService = mediaCoverService;
            _tagRepo = tagRepo;
            _diskProvider = diskProvider;
            _detectNfo = detectNfo;
        }

        private static readonly Regex NewspaperImagesRegex = new Regex(@"^(?<type>poster|banner|fanart)\.(?:png|jpg)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex SeasonImagesRegex = new Regex(@"^season(?<season>\d{2,}|-all|-specials)-(?<type>poster|banner|fanart)\.(?:png|jpg)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex IssueImageRegex = new Regex(@"-thumb\.(?:png|jpg)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public override string Name => "Kodi (XBMC) / Emby";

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

            var metadata = new MetadataFile
            {
                NewspaperId = newspaper.Id,
                Consumer = GetType().Name,
                RelativePath = newspaper.Path.GetRelativePath(path)
            };

            if (NewspaperImagesRegex.IsMatch(filename))
            {
                metadata.Type = MetadataType.NewspaperImage;
                return metadata;
            }

            var seasonMatch = SeasonImagesRegex.Match(filename);

            if (seasonMatch.Success)
            {
                metadata.Type = MetadataType.SeasonImage;

                var seasonNumberMatch = seasonMatch.Groups["season"].Value;

                if (seasonNumberMatch.Contains("specials"))
                {
                    metadata.SeasonNumber = 0;
                }
                else if (int.TryParse(seasonNumberMatch, out var seasonNumber))
                {
                    metadata.SeasonNumber = seasonNumber;
                }
                else
                {
                    return null;
                }

                return metadata;
            }

            if (IssueImageRegex.IsMatch(filename))
            {
                metadata.Type = MetadataType.IssueImage;
                return metadata;
            }

            if (filename.Equals("tvshow.nfo", StringComparison.OrdinalIgnoreCase))
            {
                metadata.Type = MetadataType.NewspaperMetadata;
                return metadata;
            }

            var parseResult = Parser.Parser.ParseTitle(filename);

            if (parseResult != null &&
                !parseResult.FullSeason &&
                Path.GetExtension(filename).Equals(".nfo", StringComparison.OrdinalIgnoreCase) &&
                _detectNfo.IsXbmcNfoFile(path))
            {
                metadata.Type = MetadataType.IssueMetadata;
                return metadata;
            }

            return null;
        }

        public override MetadataFileResult NewspaperMetadata(Newspaper newspaper, NewspaperMetadataReason reason)
        {
            if (reason == NewspaperMetadataReason.IssuesImported)
            {
                return null;
            }

            var xmlResult = string.Empty;

            if (Settings.NewspaperMetadata)
            {
                _logger.Debug("Generating Newspaper Metadata for: {0}", newspaper.Title);

                var tvShow = new XElement("tvshow");

                tvShow.Add(new XElement("title", newspaper.Title));

                if (newspaper.Ratings != null && newspaper.Ratings.Votes > 0)
                {
                    tvShow.Add(new XElement("rating", newspaper.Ratings.Value));
                }

                tvShow.Add(new XElement("plot", newspaper.Overview));
                tvShow.Add(new XElement("mpaa", newspaper.Certification));
                tvShow.Add(new XElement("id", newspaper.TvdbId));

                var uniqueId = new XElement("uniqueid", newspaper.TvdbId);
                uniqueId.SetAttributeValue("type", "tvdb");
                uniqueId.SetAttributeValue("default", true);
                tvShow.Add(uniqueId);

                if (newspaper.ImdbId.IsNotNullOrWhiteSpace())
                {
                    var imdbId = new XElement("uniqueid", newspaper.ImdbId);
                    imdbId.SetAttributeValue("type", "imdb");
                    tvShow.Add(imdbId);
                }

                if (newspaper.TmdbId > 0)
                {
                    var tmdbId = new XElement("uniqueid", newspaper.TmdbId);
                    tmdbId.SetAttributeValue("type", "tmdb");
                    tvShow.Add(tmdbId);
                }

                if (newspaper.TvMazeId > 0)
                {
                    var tvMazeId = new XElement("uniqueid", newspaper.TvMazeId);
                    tvMazeId.SetAttributeValue("type", "tvmaze");
                    tvShow.Add(tvMazeId);
                }

                foreach (var genre in newspaper.Genres)
                {
                    tvShow.Add(new XElement("genre", genre));
                }

                if (newspaper.Tags.Any())
                {
                    var tags = _tagRepo.GetTags(newspaper.Tags);

                    foreach (var tag in tags)
                    {
                        tvShow.Add(new XElement("tag", tag.Label));
                    }
                }

                tvShow.Add(new XElement("status", newspaper.Status));

                if (newspaper.FirstAired.HasValue)
                {
                    tvShow.Add(new XElement("premiered", newspaper.FirstAired.Value.ToString("yyyy-MM-dd")));
                }

                // Add support for Jellyfin's "enddate" tag
                if (newspaper.Status == NewspaperStatusType.Ended && newspaper.LastAired.HasValue)
                {
                    tvShow.Add(new XElement("enddate", newspaper.LastAired.Value.ToString("yyyy-MM-dd")));
                }

                tvShow.Add(new XElement("studio", newspaper.Network));

                foreach (var actor in newspaper.Actors)
                {
                    var xmlActor = new XElement("actor",
                        new XElement("name", actor.Name),
                        new XElement("role", actor.Character));

                    if (actor.Images.Any())
                    {
                        xmlActor.Add(new XElement("thumb", actor.Images.First().RemoteUrl));
                    }

                    tvShow.Add(xmlActor);
                }

                foreach (var season in newspaper.Seasons)
                {
                    if (season.Title.IsNotNullOrWhiteSpace())
                    {
                        var xmlNamedSeason = new XElement("namedseason", season.Title);
                        xmlNamedSeason.SetAttributeValue("number", season.SeasonNumber);
                        tvShow.Add(xmlNamedSeason);
                    }
                }

                if (Settings.NewspaperMetadataIssueGuide)
                {
                    var issueGuide = new KodiIssueGuide(newspaper);
                    var serializerSettings = STJson.GetSerializerSettings();
                    serializerSettings.WriteIndented = false;

                    tvShow.Add(new XElement("issueguide", JsonSerializer.Serialize(issueGuide, serializerSettings)));
                }

                var doc = new XDocument(tvShow)
                {
                    Declaration = new XDeclaration("1.0", "UTF-8", "yes"),
                };

                var sb = new StringBuilder();
                using var sw = new Utf8StringWriter();
                using var xw = XmlWriter.Create(sw, new XmlWriterSettings
                {
                    Encoding = Encoding.UTF8,
                    Indent = true
                });

                doc.Save(xw);
                xw.Flush();

                xmlResult += sw.ToString();
            }

            if (Settings.NewspaperMetadataUrl)
            {
                if (Settings.NewspaperMetadata)
                {
                    xmlResult += Environment.NewLine;
                }

                xmlResult += "https://www.thetvdb.com/?tab=newspaper&id=" + newspaper.TvdbId;
            }

            return xmlResult.IsNullOrWhiteSpace() ? null : new MetadataFileResult("tvshow.nfo", xmlResult);
        }

        public override MetadataFileResult IssueMetadata(Newspaper newspaper, IssueFile issueFile)
        {
            if (!Settings.IssueMetadata)
            {
                return null;
            }

            _logger.Debug("Generating Issue Metadata for: {0}", Path.Combine(newspaper.Path, issueFile.RelativePath));

            var watched = GetExistingWatchedStatus(newspaper, issueFile.RelativePath);

            var xws = new XmlWriterSettings
            {
                Encoding = Encoding.UTF8,
                Indent = true,
                ConformanceLevel =  ConformanceLevel.Fragment
            };

            using var sw = new Utf8StringWriter();
            using var xw = XmlWriter.Create(sw, xws);

            xw.WriteProcessingInstruction("xml", "version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"");

            foreach (var issue in issueFile.Issues.Value)
            {
                var image = issue.Images.SingleOrDefault(i => i.CoverType == MediaCoverTypes.Screenshot);

                var details = new XElement("issuedetails");
                details.Add(new XElement("title", issue.Title));
                details.Add(new XElement("season", issue.SeasonNumber));
                details.Add(new XElement("issue", issue.IssueNumber));
                details.Add(new XElement("aired", issue.AirDate));
                details.Add(new XElement("plot", issue.Overview));

                if (issue.SeasonNumber == 0 && issue.AiredAfterSeasonNumber.HasValue)
                {
                    details.Add(new XElement("displayafterseason", issue.AiredAfterSeasonNumber));
                }
                else if (issue.SeasonNumber == 0 && issue.AiredBeforeSeasonNumber.HasValue)
                {
                    details.Add(new XElement("displayseason", issue.AiredBeforeSeasonNumber));
                    details.Add(new XElement("displayissue", issue.AiredBeforeIssueNumber ?? -1));
                }

                var tvdbId = new XElement("uniqueid", issue.TvdbId);
                tvdbId.SetAttributeValue("type", "tvdb");
                tvdbId.SetAttributeValue("default", true);
                details.Add(tvdbId);

                var newsarrId = new XElement("uniqueid", issue.Id);
                newsarrId.SetAttributeValue("type", "newsarr");
                details.Add(newsarrId);

                if (image == null)
                {
                    details.Add(new XElement("thumb"));
                }
                else if (Settings.IssueImageThumb)
                {
                    details.Add(new XElement("thumb", image.RemoteUrl));
                }

                details.Add(new XElement("watched", watched));

                if (issue.Ratings != null && issue.Ratings.Votes > 0)
                {
                    details.Add(new XElement("rating", issue.Ratings.Value));
                }

                if (issueFile.MediaInfo != null)
                {
                    var sceneName = issueFile.GetSceneOrFileName();

                    var fileInfo = new XElement("fileinfo");
                    var streamDetails = new XElement("streamdetails");

                    var video = new XElement("video");
                    video.Add(new XElement("aspect", (float)issueFile.MediaInfo.Width / (float)issueFile.MediaInfo.Height));
                    video.Add(new XElement("bitrate", issueFile.MediaInfo.VideoBitrate));
                    video.Add(new XElement("codec", issueFile.MediaInfo.VideoFormat));
                    video.Add(new XElement("framerate", issueFile.MediaInfo.VideoFps.ToString("0.###")));
                    video.Add(new XElement("height", issueFile.MediaInfo.Height));
                    video.Add(new XElement("scantype", issueFile.MediaInfo.ScanType));
                    video.Add(new XElement("width", issueFile.MediaInfo.Width));

                    video.Add(new XElement("duration", issueFile.MediaInfo.RunTime.TotalMinutes));
                    video.Add(new XElement("durationinseconds", Math.Round(issueFile.MediaInfo.RunTime.TotalSeconds)));

                    if (issueFile.MediaInfo.VideoHdrFormat is HdrFormat.DolbyVision or HdrFormat.DolbyVisionHdr10 or HdrFormat.DolbyVisionHdr10Plus or HdrFormat.DolbyVisionHlg or HdrFormat.DolbyVisionSdr)
                    {
                        video.Add(new XElement("hdrtype", "dolbyvision"));
                    }
                    else if (issueFile.MediaInfo.VideoHdrFormat is HdrFormat.Hdr10 or HdrFormat.Hdr10Plus or HdrFormat.Pq10)
                    {
                        video.Add(new XElement("hdrtype", "hdr10"));
                    }
                    else if (issueFile.MediaInfo.VideoHdrFormat == HdrFormat.Hlg10)
                    {
                        video.Add(new XElement("hdrtype", "hlg"));
                    }
                    else if (issueFile.MediaInfo.VideoHdrFormat == HdrFormat.None)
                    {
                        video.Add(new XElement("hdrtype", ""));
                    }

                    streamDetails.Add(video);

                    if (issueFile.MediaInfo.AudioStreams is { Count: > 0 })
                    {
                        foreach (var audioStream in issueFile.MediaInfo.AudioStreams)
                        {
                            var audio = new XElement("audio");
                            audio.Add(new XElement("bitrate", audioStream.Bitrate));
                            audio.Add(new XElement("channels", audioStream.Channels));
                            audio.Add(new XElement("codec", XbmcMetadataFormatter.FormatAudioCodec(audioStream)));
                            audio.Add(new XElement("language", audioStream.Language));
                            streamDetails.Add(audio);
                        }
                    }

                    if (issueFile.MediaInfo.SubtitleStreams is { Count: > 0 })
                    {
                        foreach (var subtitleStream in issueFile.MediaInfo.SubtitleStreams)
                        {
                            var subtitle = new XElement("subtitle");
                            subtitle.Add(new XElement("language", subtitleStream.Language));
                            streamDetails.Add(subtitle);
                        }
                    }

                    fileInfo.Add(streamDetails);
                    details.Add(fileInfo);
                }

                // Todo: get guest stars, writer and director
                // details.Add(new XElement("credits", tvdbIssue.Writer.FirstOrDefault()));
                // details.Add(new XElement("director", tvdbIssue.Directors.FirstOrDefault()));

                details.WriteTo(xw);
            }

            xw.Flush();
            var xmlResult = sw.ToString();

            return new MetadataFileResult(GetIssueMetadataFilename(issueFile.RelativePath), xmlResult.Trim(Environment.NewLine.ToCharArray()));
        }

        public override List<ImageFileResult> NewspaperImages(Newspaper newspaper)
        {
            if (!Settings.NewspaperImages)
            {
                return new List<ImageFileResult>();
            }

            return ProcessNewspaperImages(newspaper).ToList();
        }

        public override List<ImageFileResult> SeasonImages(Newspaper newspaper, Season season)
        {
            if (!Settings.SeasonImages)
            {
                return new List<ImageFileResult>();
            }

            return ProcessSeasonImages(newspaper, season).ToList();
        }

        public override List<ImageFileResult> IssueImages(Newspaper newspaper, IssueFile issueFile)
        {
            if (!Settings.IssueImages)
            {
                return new List<ImageFileResult>();
            }

            try
            {
                var firstIssue = issueFile.Issues.Value.FirstOrDefault();

                if (firstIssue == null)
                {
                    _logger.Debug("Issue file has no associated issues, potentially a duplicate file");
                    return new List<ImageFileResult>();
                }

                var screenshot = firstIssue.Images.SingleOrDefault(i => i.CoverType == MediaCoverTypes.Screenshot);

                if (screenshot == null)
                {
                    _logger.Debug("Issue screenshot not available");
                    return new List<ImageFileResult>();
                }

                return new List<ImageFileResult>
                   {
                       new ImageFileResult(GetIssueImageFilename(issueFile.RelativePath), screenshot.RemoteUrl)
                   };
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to process issue image for file: {0}", Path.Combine(newspaper.Path, issueFile.RelativePath));

                return new List<ImageFileResult>();
            }
        }

        private IEnumerable<ImageFileResult> ProcessNewspaperImages(Newspaper newspaper)
        {
            foreach (var image in newspaper.Images)
            {
                var source = _mediaCoverService.GetCoverPath(newspaper.Id, image.CoverType);
                var destination = image.CoverType.ToString().ToLowerInvariant() + Path.GetExtension(source);

                yield return new ImageFileResult(destination, source);
            }
        }

        private IEnumerable<ImageFileResult> ProcessSeasonImages(Newspaper newspaper, Season season)
        {
            foreach (var image in season.Images)
            {
                var filename = string.Format("season{0:00}-{1}.jpg", season.SeasonNumber, image.CoverType.ToString().ToLower());

                if (season.SeasonNumber == 0)
                {
                    filename = string.Format("season-specials-{0}.jpg", image.CoverType.ToString().ToLower());
                }

                yield return new ImageFileResult(filename, image.RemoteUrl);
            }
        }

        private string GetIssueMetadataFilename(string issueFilePath)
        {
            return Path.ChangeExtension(issueFilePath, "nfo");
        }

        private string GetIssueImageFilename(string issueFilePath)
        {
            return Path.ChangeExtension(issueFilePath, "").Trim('.') + "-thumb.jpg";
        }

        private bool GetExistingWatchedStatus(Newspaper newspaper, string issueFilePath)
        {
            var fullPath = Path.Combine(newspaper.Path, GetIssueMetadataFilename(issueFilePath));

            if (!_diskProvider.FileExists(fullPath))
            {
                return false;
            }

            var fileContent = _diskProvider.ReadAllText(fullPath);

            return Regex.IsMatch(fileContent, "<watched>true</watched>");
        }
    }
}
