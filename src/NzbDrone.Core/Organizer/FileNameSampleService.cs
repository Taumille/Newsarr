using System.Collections.Generic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Organizer
{
    public interface IFilenameSampleService
    {
        SampleResult GetStandardSample(NamingConfig nameSpec);
        SampleResult GetMultiIssueSample(NamingConfig nameSpec);
        SampleResult GetDailySample(NamingConfig nameSpec);
        SampleResult GetAnimeSample(NamingConfig nameSpec);
        SampleResult GetAnimeMultiIssueSample(NamingConfig nameSpec);
        string GetNewspaperFolderSample(NamingConfig nameSpec);
        string GetSeasonFolderSample(NamingConfig nameSpec);
        string GetSpecialsFolderSample(NamingConfig nameSpec);
    }

    public class FileNameSampleService : IFilenameSampleService
    {
        private readonly IBuildFileNames _buildFileNames;
        private static Newspaper _standardNewspaper;
        private static Newspaper _dailyNewspaper;
        private static Newspaper _animeNewspaper;
        private static Issue _issue1;
        private static Issue _issue2;
        private static Issue _issue3;
        private static List<Issue> _singleIssue;
        private static List<Issue> _multiIssues;
        private static IssueFile _singleIssueFile;
        private static IssueFile _multiIssueFile;
        private static IssueFile _dailyIssueFile;
        private static IssueFile _animeIssueFile;
        private static IssueFile _animeMultiIssueFile;
        private static List<CustomFormat> _customFormats;

        public FileNameSampleService(IBuildFileNames buildFileNames)
        {
            _buildFileNames = buildFileNames;

            _standardNewspaper = new Newspaper
            {
                NewspaperType = NewspaperTypes.Standard,
                Title = "The Newspaper Title's!",
                Year = 2010,
                ImdbId = "tt12345",
                TvdbId = 12345,
                TvMazeId = 54321,
                TmdbId = 11223,
                Seasons = new List<Season>
                {
                    new Season
                    {
                        SeasonNumber = 1,
                        Title = "Part 1"
                    }
                }
            };

            _dailyNewspaper = new Newspaper
            {
                NewspaperType = NewspaperTypes.Daily,
                Title = "The Newspaper Title's!",
                Year = 2010,
                ImdbId = "tt12345",
                TvdbId = 12345,
                TvMazeId = 54321,
                TmdbId = 11223,
                Seasons = new List<Season>
                {
                    new Season
                    {
                        SeasonNumber = 1,
                        Title = "Part 1"
                    }
                }
            };

            _animeNewspaper = new Newspaper
            {
                NewspaperType = NewspaperTypes.Anime,
                Title = "The Newspaper Title's!",
                Year = 2010,
                ImdbId = "tt12345",
                TvdbId = 12345,
                TvMazeId = 54321,
                TmdbId = 11223,
                Seasons = new List<Season>
                {
                    new Season
                    {
                        SeasonNumber = 1,
                        Title = "Part 1"
                    }
                }
            };

            _issue1 = new Issue
            {
                SeasonNumber = 1,
                IssueNumber = 1,
                Title = "Issue Title (1)",
                AirDate = "2013-10-30",
                AbsoluteIssueNumber = 1,
            };

            _issue2 = new Issue
            {
                SeasonNumber = 1,
                IssueNumber = 2,
                Title = "Issue Title (2)",
                AbsoluteIssueNumber = 2
            };

            _issue3 = new Issue
            {
                SeasonNumber = 1,
                IssueNumber = 3,
                Title = "Issue Title (3)",
                AbsoluteIssueNumber = 3
            };

            _singleIssue = new List<Issue> { _issue1 };
            _multiIssues = new List<Issue> { _issue1, _issue2, _issue3 };

            var mediaInfo = new MediaInfoModel
            {
                VideoFormat = "AVC",
                VideoBitDepth = 10,
                VideoColourPrimaries = "bt2020",
                VideoTransferCharacteristics = "HLG",
                AudioStreams =
                [
                    new MediaInfoAudioStreamModel
                    {
                        Language = "ger",
                        Format = "dts",
                        Channels = 6,
                        ChannelPositions = "5.1",
                    }
                ],
                SubtitleStreams =
                [
                    new MediaInfoSubtitleStreamModel { Language = "eng" },
                    new MediaInfoSubtitleStreamModel { Language = "ger" }
                ],
            };

            var mediaInfoAnime = new MediaInfoModel
            {
                VideoFormat = "AVC",
                VideoBitDepth = 10,
                VideoColourPrimaries = "BT.2020",
                VideoTransferCharacteristics = "HLG",
                AudioStreams =
                [
                    new MediaInfoAudioStreamModel
                    {
                        Language = "jpn",
                        Format = "dts",
                        Channels = 6,
                        ChannelPositions = "5.1",
                    }
                ],
                SubtitleStreams =
                [
                    new MediaInfoSubtitleStreamModel { Language = "jpn" },
                    new MediaInfoSubtitleStreamModel { Language = "eng" }
                ],
            };

            _customFormats = new List<CustomFormat>
            {
                new CustomFormat
                {
                    Name = "Surround Sound",
                    IncludeCustomFormatWhenRenaming = true
                },
                new CustomFormat
                {
                    Name = "x264",
                    IncludeCustomFormatWhenRenaming = true
                }
            };

            _singleIssueFile = new IssueFile
            {
                Quality = new QualityModel(Quality.WEBDL1080p, new Revision(2)),
                RelativePath = "The.Newspaper.Title's!.S01E01.1080p.WEBDL.x264-EVOLVE.mkv",
                SceneName = "The.Newspaper.Title's!.S01E01.1080p.WEBDL.x264-EVOLVE",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo
            };

            _multiIssueFile = new IssueFile
            {
                Quality = new QualityModel(Quality.WEBDL1080p, new Revision(2)),
                RelativePath = "The.Newspaper.Title's!.S01E01-E03.1080p.WEBDL.x264-EVOLVE.mkv",
                SceneName = "The.Newspaper.Title's!.S01E01-E03.1080p.WEBDL.x264-EVOLVE",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
            };

            _dailyIssueFile = new IssueFile
            {
                Quality = new QualityModel(Quality.WEBDL1080p, new Revision(2)),
                RelativePath = "The.Newspaper.Title's!.2013.10.30.1080p.WEBDL.x264-EVOLVE.mkv",
                SceneName = "The.Newspaper.Title's!.2013.10.30.1080p.WEBDL.x264-EVOLVE",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo
            };

            _animeIssueFile = new IssueFile
            {
                Quality = new QualityModel(Quality.WEBDL1080p, new Revision(2)),
                RelativePath = "[RlsGroup] The Newspaper Title's! - 001 [1080P].mkv",
                SceneName = "[RlsGroup] The Newspaper Title's! - 001 [1080P]",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfoAnime
            };

            _animeMultiIssueFile = new IssueFile
            {
                Quality = new QualityModel(Quality.WEBDL1080p, new Revision(2)),
                RelativePath = "[RlsGroup] The Newspaper Title's! - 001 - 103 [1080p].mkv",
                SceneName = "[RlsGroup] The Newspaper Title's! - 001 - 103 [1080p]",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfoAnime
            };
        }

        public SampleResult GetStandardSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleIssue, _standardNewspaper, _singleIssueFile, nameSpec, _customFormats),
                Newspaper = _standardNewspaper,
                Issues = _singleIssue,
                IssueFile = _singleIssueFile
            };

            return result;
        }

        public SampleResult GetMultiIssueSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_multiIssues, _standardNewspaper, _multiIssueFile, nameSpec, _customFormats),
                Newspaper = _standardNewspaper,
                Issues = _multiIssues,
                IssueFile = _multiIssueFile
            };

            return result;
        }

        public SampleResult GetDailySample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleIssue, _dailyNewspaper, _dailyIssueFile, nameSpec, _customFormats),
                Newspaper = _dailyNewspaper,
                Issues = _singleIssue,
                IssueFile = _dailyIssueFile
            };

            return result;
        }

        public SampleResult GetAnimeSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleIssue, _animeNewspaper, _animeIssueFile, nameSpec, _customFormats),
                Newspaper = _animeNewspaper,
                Issues = _singleIssue,
                IssueFile = _animeIssueFile
            };

            return result;
        }

        public SampleResult GetAnimeMultiIssueSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_multiIssues, _animeNewspaper, _animeMultiIssueFile, nameSpec, _customFormats),
                Newspaper = _animeNewspaper,
                Issues = _multiIssues,
                IssueFile = _animeMultiIssueFile
            };

            return result;
        }

        public string GetNewspaperFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetNewspaperFolder(_standardNewspaper, nameSpec);
        }

        public string GetSeasonFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetSeasonFolder(_standardNewspaper, _issue1.SeasonNumber, nameSpec);
        }

        public string GetSpecialsFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetSeasonFolder(_standardNewspaper, 0, nameSpec);
        }

        private string BuildSample(List<Issue> issues, Newspaper newspaper, IssueFile issueFile, NamingConfig nameSpec, List<CustomFormat> customFormats)
        {
            try
            {
                return _buildFileNames.BuildFileName(issues, newspaper, issueFile, "", nameSpec, customFormats);
            }
            catch (NamingFormatException)
            {
                return string.Empty;
            }
        }
    }
}
