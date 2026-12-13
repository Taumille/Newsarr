using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class FileNameBuilderFixture : CoreTest<FileNameBuilder>
    {
        private Newspaper _newspaper;
        private Issue _issue1;
        private IssueFile _issueFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>
                    .CreateNew()
                    .With(s => s.Title = "South Park")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameIssues = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _issue1 = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.SeasonNumber = 15)
                            .With(e => e.IssueNumber = 6)
                            .With(e => e.AbsoluteIssueNumber = 100)
                            .Build();

            _issueFile = new IssueFile { Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "NewsarrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        private void GivenProper()
        {
            _issueFile.Quality.Revision.Version = 2;
        }

        private void GivenReal()
        {
            _issueFile.Quality.Revision.Real = 1;
        }

        [Test]
        public void should_replace_Newspaper_space_Title()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park");
        }

        [Test]
        public void should_replace_Newspaper_underscore_Title()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper_Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South_Park");
        }

        [Test]
        public void should_replace_Newspaper_dot_Title()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park");
        }

        [Test]
        public void should_replace_Newspaper_dash_Title()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper-Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South-Park");
        }

        [Test]
        public void should_replace_NEWSPAPER_TITLE_with_all_caps()
        {
            _namingConfig.StandardIssueFormat = "{NEWSPAPER TITLE}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("SOUTH PARK");
        }

        [Test]
        public void should_replace_NEWSPAPER_TITLE_with_random_casing_should_keep_original_casing()
        {
            _namingConfig.StandardIssueFormat = "{nEwSpApEr-tItLE}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(_newspaper.Title.Replace(' ', '-'));
        }

        [Test]
        public void should_replace_newspaper_title_with_all_lower_case()
        {
            _namingConfig.StandardIssueFormat = "{newspaper title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("south park");
        }

        [Test]
        public void should_cleanup_Newspaper_Title()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.CleanTitle}";
            _newspaper.Title = "South Park (1997)";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.1997");
        }

        [Test]
        public void should_replace_issue_title()
        {
            _namingConfig.StandardIssueFormat = "{Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("City Sushi");
        }

        [Test]
        public void should_replace_issue_title_if_pattern_has_random_casing()
        {
            _namingConfig.StandardIssueFormat = "{iSsUe-tItLe}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("City-Sushi");
        }

        [Test]
        public void should_replace_season_number_with_single_digit()
        {
            _issue1.SeasonNumber = 1;
            _namingConfig.StandardIssueFormat = "{season}x{issue}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("1x6");
        }

        [Test]
        public void should_replace_season00_number_with_two_digits()
        {
            _issue1.SeasonNumber = 1;
            _namingConfig.StandardIssueFormat = "{season:00}x{issue}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("01x6");
        }

        [Test]
        public void should_replace_issue_number_with_single_digit()
        {
            _issue1.SeasonNumber = 1;
            _namingConfig.StandardIssueFormat = "{season}x{issue}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("1x6");
        }

        [Test]
        public void should_replace_issue00_number_with_two_digits()
        {
            _issue1.SeasonNumber = 1;
            _namingConfig.StandardIssueFormat = "{season}x{issue:00}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("1x06");
        }

        [Test]
        public void should_replace_quality_title()
        {
            _namingConfig.StandardIssueFormat = "{Quality Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("HDTV-720p");
        }

        [Test]
        public void should_replace_quality_proper_with_proper()
        {
            _namingConfig.StandardIssueFormat = "{Quality Proper}";
            GivenProper();

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("Proper");
        }

        [Test]
        public void should_replace_quality_real_with_real()
        {
            _namingConfig.StandardIssueFormat = "{Quality Real}";
            GivenReal();

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("REAL");
        }

        [Test]
        public void should_replace_all_contents_in_pattern()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} [{Quality Title}]";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park - S15E06 - City Sushi [HDTV-720p]");
        }

        [TestCase("Some Escaped {{ String", "Some Escaped { String")]
        [TestCase("Some Escaped }} String", "Some Escaped } String")]
        [TestCase("Some Escaped {{Newspaper Title}} String", "Some Escaped {Newspaper Title} String")]
        [TestCase("Some Escaped {{{Newspaper Title}}} String", "Some Escaped {South Park} String")]
        public void should_escape_token_in_format(string format, string expected)
        {
            _namingConfig.StandardIssueFormat = format;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(expected);
        }

        [Test]
        public void should_escape_token_in_title()
        {
            _namingConfig.StandardIssueFormat = "Some Unescaped {Newspaper Title} String";
            _newspaper.Title = "My {Quality Full} Title";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("Some Unescaped My {Quality Full} Title String");
        }

        [Test]
        public void use_file_name_when_sceneName_is_null()
        {
            _namingConfig.RenameIssues = false;
            _issueFile.RelativePath = "30 Rock - S01E01 - Test";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_issueFile.RelativePath));
        }

        [Test]
        public void use_path_when_sceneName_and_relative_path_are_null()
        {
            _namingConfig.RenameIssues = false;
            _issueFile.RelativePath = null;
            _issueFile.Path = @"C:\Test\Unsorted\Newspaper - S01E01 - Test".AsOsAgnostic();

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_issueFile.Path));
        }

        [Test]
        public void use_file_name_when_sceneName_is_not_null()
        {
            _namingConfig.RenameIssues = false;
            _issueFile.SceneName = "30.Rock.S01E01.xvid-LOL";
            _issueFile.RelativePath = "30 Rock - S01E01 - Test";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("30.Rock.S01E01.xvid-LOL");
        }

        [Test]
        public void should_replace_illegal_characters_when_renaming_is_disabled()
        {
            _namingConfig.RenameIssues = false;
            _namingConfig.ReplaceIllegalCharacters = true;
            _namingConfig.ColonReplacementFormat = ColonReplacementFormat.Smart;

            _issueFile.SceneName = "30.Rock.S01E01.xvid:LOL";
            _issueFile.RelativePath = "30 Rock - S01E01 - Test";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                .Should().Be("30.Rock.S01E01.xvid-LOL");
        }

        [Test]
        public void should_use_airDate_if_newspaper_isDaily_and_not_a_special()
        {
            _namingConfig.DailyIssueFormat = "{Newspaper Title} - {air-date} - {Issue Title}";

            _newspaper.Title = "The Daily Show with Jon Stewart";
            _newspaper.NewspaperType = NewspaperTypes.Daily;

            _issue1.AirDate = "2012-12-13";
            _issue1.Title = "Kristen Stewart";
            _issue1.SeasonNumber = 1;
            _issue1.IssueNumber = 5;

            _issueFile.SeasonNumber = 1;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("The Daily Show with Jon Stewart - 2012-12-13 - Kristen Stewart");
        }

        [Test]
        public void should_use_standard_if_newspaper_isDaily_special()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";

            _newspaper.Title = "The Daily Show with Jon Stewart";
            _newspaper.NewspaperType = NewspaperTypes.Daily;

            _issue1.AirDate = "2012-12-13";
            _issue1.Title = "Kristen Stewart";
            _issue1.SeasonNumber = 0;
            _issue1.IssueNumber = 5;

            _issueFile.SeasonNumber = 0;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("The Daily Show with Jon Stewart - S00E05 - Kristen Stewart");
        }

        [Test]
        public void should_set_airdate_to_unknown_if_not_available()
        {
            _namingConfig.DailyIssueFormat = "{Newspaper Title} - {Air-Date} - {Issue Title}";

            _newspaper.Title = "The Daily Show with Jon Stewart";
            _newspaper.NewspaperType = NewspaperTypes.Daily;

            _issue1.AirDate = null;
            _issue1.Title = "Kristen Stewart";
            _issue1.SeasonNumber = 1;
            _issue1.IssueNumber = 5;

            _issueFile.SeasonNumber = 1;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("The Daily Show with Jon Stewart - Unknown - Kristen Stewart");
        }

        [Test]
        public void should_not_clean_issue_title_if_there_is_only_one()
        {
            var title = "City Sushi (1)";
            _issue1.Title = title;

            _namingConfig.StandardIssueFormat = "{Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(title);
        }

        [Test]
        public void should_should_replace_release_group()
        {
            _namingConfig.StandardIssueFormat = "{Release Group}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(_issueFile.ReleaseGroup);
        }

        [Test]
        public void should_be_able_to_use_original_title()
        {
            _newspaper.Title = "30 Rock";
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - {Original Title}";

            _issueFile.SceneName = "30.Rock.S01E01.xvid-LOL";
            _issueFile.RelativePath = "30 Rock - S01E01 - Test";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("30 Rock - 30.Rock.S01E01.xvid-LOL");
        }

        [Test]
        public void should_trim_periods_from_end_of_issue_title()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Scene;

            var issue = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "Part 1.")
                            .With(e => e.SeasonNumber = 6)
                            .With(e => e.IssueNumber = 6)
                            .Build();

            Subject.BuildFileName(new List<Issue> { issue }, new Newspaper { Title = "30 Rock" }, _issueFile)
                   .Should().Be("30 Rock - S06E06 - Part 1");
        }

        [Test]
        public void should_trim_question_marks_from_end_of_issue_title()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Scene;

            var issue = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "Part 1?")
                            .With(e => e.SeasonNumber = 6)
                            .With(e => e.IssueNumber = 6)
                            .Build();

            Subject.BuildFileName(new List<Issue> { issue }, new Newspaper { Title = "30 Rock" }, _issueFile)
                   .Should().Be("30 Rock - S06E06 - Part 1");
        }

        [Test]
        public void should_replace_double_period_with_single_period()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}";

            var issue = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "Part 1")
                            .With(e => e.SeasonNumber = 6)
                            .With(e => e.IssueNumber = 6)
                            .Build();

            Subject.BuildFileName(new List<Issue> { issue }, new Newspaper { Title = "Chicago P.D." }, _issueFile)
                   .Should().Be("Chicago.P.D.S06E06.Part.1");
        }

        [Test]
        public void should_replace_triple_period_with_single_period()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}";

            var issue = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "Part 1")
                            .With(e => e.SeasonNumber = 6)
                            .With(e => e.IssueNumber = 6)
                            .Build();

            Subject.BuildFileName(new List<Issue> { issue }, new Newspaper { Title = "Chicago P.D.." }, _issueFile)
                   .Should().Be("Chicago.P.D.S06E06.Part.1");
        }

        [Test]
        public void should_not_replace_absolute_numbering_when_newspaper_is_not_anime()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.S{season:00}E{issue:00}.{absolute:00}.{Issue.Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.S15E06.City.Sushi");
        }

        [Test]
        public void should_replace_standard_and_absolute_numbering_when_newspaper_is_anime()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.AnimeIssueFormat = "{Newspaper.Title}.S{season:00}E{issue:00}.{absolute:00}.{Issue.Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.S15E06.100.City.Sushi");
        }

        [Test]
        public void should_replace_standard_numbering_when_newspaper_is_anime()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.AnimeIssueFormat = "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.S15E06.City.Sushi");
        }

        [Test]
        public void should_replace_absolute_numbering_when_newspaper_is_anime()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.AnimeIssueFormat = "{Newspaper.Title}.{absolute:00}.{Issue.Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.100.City.Sushi");
        }

        [Test]
        public void should_replace_duplicate_numbering_individually()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.AnimeIssueFormat = "{Newspaper.Title}.{season}x{issue:00}.{absolute:000}\\{Newspaper.Title}.S{season:00}E{issue:00}.{absolute:00}.{Issue.Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.15x06.100\\South.Park.S15E06.100.City.Sushi".AsOsAgnostic());
        }

        [Test]
        public void should_replace_individual_season_issue_tokens()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} Season {season:0000} Issue {issue:0000}\\{Newspaper.Title}.S{season:00}E{issue:00}.{absolute:00}.{Issue.Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park Season 0015 Issue 0006\\South.Park.S15E06.100.City.Sushi".AsOsAgnostic());
        }

        [Test]
        public void should_use_standard_naming_when_anime_issue_has_no_absolute_number()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _issue1.AbsoluteIssueNumber = null;

            _namingConfig.StandardIssueFormat = "{Newspaper Title} - {season:0}x{issue:00} - {Issue Title}";
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {absolute:000} - {Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1, }, _newspaper, _issueFile)
                   .Should().Be("South Park - 15x06 - City Sushi");
        }

        [Test]
        public void should_include_affixes_if_value_not_empty()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.S{season:00}E{issue:00}{_Issue.Title_}{Quality.Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.S15E06_City.Sushi_HDTV-720p");
        }

        [Test]
        public void should_not_include_affixes_if_value_empty()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.S{season:00}E{issue:00}{_Issue.Title_}";

            _issue1.Title = "";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.S15E06");
        }

        [Test]
        public void should_format_mediainfo_properly()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}.{MEDIAINFO.FULL}";

            _issueFile.MediaInfo = new Core.MediaFiles.MediaInfo.MediaInfoModel()
            {
                VideoFormat = "h264",
                AudioStreams =
                [
                    new MediaInfoAudioStreamModel
                    {
                        Format = "dts",
                        Language = "eng",
                    },
                    new MediaInfoAudioStreamModel
                    {
                        Format = "dts",
                        Language = "spa",
                    },
                ],
                SubtitleStreams =
                [
                    new MediaInfoSubtitleStreamModel { Language = "eng" },
                    new MediaInfoSubtitleStreamModel { Language = "spa" },
                    new MediaInfoSubtitleStreamModel { Language = "ita" },
                ],
            };

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.S15E06.City.Sushi.H264.DTS[EN+ES].[EN+ES+IT]");
        }

        [TestCase("nob", "NB")]
        [TestCase("swe", "SV")]
        [TestCase("zho", "ZH")]
        [TestCase("chi", "ZH")]
        [TestCase("fre", "FR")]
        [TestCase("rum", "RO")]
        [TestCase("per", "FA")]
        [TestCase("ger", "DE")]
        [TestCase("gsw", "DE")]
        [TestCase("cze", "CS")]
        [TestCase("ice", "IS")]
        [TestCase("dut", "NL")]
        [TestCase("nor", "NO")]
        [TestCase("geo", "KA")]
        [TestCase("kat", "KA")]
        [TestCase("gle", "GA")]
        public void should_format_languagecodes_properly(string language, string code)
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}.{MEDIAINFO.FULL}";

            _issueFile.MediaInfo = new Core.MediaFiles.MediaInfo.MediaInfoModel()
            {
                VideoFormat = "h264",
                AudioStreams =
                [
                    new MediaInfoAudioStreamModel
                    {
                        Format = "dts",
                        Channels = 6,
                        Language = "eng",
                    },
                ],
                SubtitleStreams =
                [
                    new MediaInfoSubtitleStreamModel { Language = language },
                ],
                SchemaRevision = 3
            };

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be($"South.Park.S15E06.City.Sushi.H264.DTS.[{code}]");
        }

        [Test]
        public void should_exclude_english_in_mediainfo_audio_language()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}.{MEDIAINFO.FULL}";

            _issueFile.MediaInfo = new Core.MediaFiles.MediaInfo.MediaInfoModel()
            {
                VideoFormat = "h264",
                AudioStreams =
                [
                    new MediaInfoAudioStreamModel
                    {
                        Format = "dts",
                        Language = "eng",
                    },
                ],
                SubtitleStreams =
                [
                    new MediaInfoSubtitleStreamModel { Language = "eng" },
                    new MediaInfoSubtitleStreamModel { Language = "spa" },
                    new MediaInfoSubtitleStreamModel { Language = "ita" },
                ],
            };

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.S15E06.City.Sushi.H264.DTS.[EN+ES+IT]");
        }

        [Ignore("not currently supported")]
        [Test]
        public void should_remove_duplicate_non_word_characters()
        {
            _newspaper.Title = "Venture Bros.";
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.{season}x{issue:00}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("Venture.Bros.15x06");
        }

        [Test]
        public void should_use_existing_filename_when_scene_name_is_not_available()
        {
            _namingConfig.RenameIssues = true;
            _namingConfig.StandardIssueFormat = "{Original Title}";

            _issueFile.SceneName = null;
            _issueFile.RelativePath = "existing.file.mkv";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_issueFile.RelativePath));
        }

        [Test]
        public void should_be_able_to_use_only_original_title()
        {
            _newspaper.Title = "30 Rock";
            _namingConfig.StandardIssueFormat = "{Original Title}";

            _issueFile.SceneName = "30.Rock.S01E01.xvid-LOL";
            _issueFile.RelativePath = "30 Rock - S01E01 - Test";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("30.Rock.S01E01.xvid-LOL");
        }

        [Test]
        public void should_allow_period_between_season_and_issue()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.S{season:00}.E{issue:00}.{Issue.Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South.Park.S15.E06.City.Sushi");
        }

        [Test]
        public void should_allow_space_between_season_and_issue()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00} E{issue:00} - {Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park - S15 E06 - City Sushi");
        }

        [Test]
        public void should_replace_quality_proper_with_v2_for_anime_v2()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.AnimeIssueFormat = "{Quality Proper}";

            GivenProper();

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("v2");
        }

        [Test]
        public void should_not_include_quality_proper_when_release_is_not_a_proper()
        {
            _namingConfig.StandardIssueFormat = "{Quality Title} {Quality Proper}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("HDTV-720p");
        }

        [Test]
        public void should_wrap_proper_in_square_brackets()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} [{Quality Title}] {[Quality Proper]}";

            GivenProper();

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park - S15E06 [HDTV-720p] [Proper]");
        }

        [Test]
        public void should_not_wrap_proper_in_square_brackets_when_not_a_proper()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} [{Quality Title}] {[Quality Proper]}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park - S15E06 [HDTV-720p]");
        }

        [Test]
        public void should_replace_quality_full_with_quality_title_only_when_not_a_proper()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} [{Quality Full}]";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park - S15E06 [HDTV-720p]");
        }

        [Test]
        public void should_replace_quality_full_with_quality_title_and_proper_only_when_a_proper()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} [{Quality Full}]";

            GivenProper();

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park - S15E06 [HDTV-720p Proper]");
        }

        [Test]
        public void should_replace_quality_full_with_quality_title_and_real_when_a_real()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} [{Quality Full}]";
            GivenReal();

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park - S15E06 [HDTV-720p REAL]");
        }

        [TestCase(' ')]
        [TestCase('-')]
        [TestCase('.')]
        [TestCase('_')]
        public void should_trim_extra_separators_from_end_when_quality_proper_is_not_included(char separator)
        {
            _namingConfig.StandardIssueFormat = string.Format("{{Quality{0}Title}}{0}{{Quality{0}Proper}}", separator);

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("HDTV-720p");
        }

        [TestCase(' ')]
        [TestCase('-')]
        [TestCase('.')]
        [TestCase('_')]
        public void should_trim_extra_separators_from_middle_when_quality_proper_is_not_included(char separator)
        {
            _namingConfig.StandardIssueFormat = string.Format("{{Quality{0}Title}}{0}{{Quality{0}Proper}}{0}{{Issue{0}Title}}", separator);

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(string.Format("HDTV-720p{0}City{0}Sushi", separator));
        }

        [Test]
        public void should_not_require_a_separator_between_tokens()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.AnimeIssueFormat = "[{Release Group}]{Newspaper.CleanTitle}.{absolute:000}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("[NewsarrTest]South.Park.100");
        }

        [Test]
        public void should_be_able_to_use_original_filename_only()
        {
            _newspaper.Title = "30 Rock";
            _namingConfig.StandardIssueFormat = "{Original Filename}";

            _issueFile.SceneName = "30.Rock.S01E01.xvid-LOL";
            _issueFile.RelativePath = "30 Rock - S01E01 - Test";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("30 Rock - S01E01 - Test");
        }

        [Test]
        public void should_use_Newsarr_as_release_group_when_not_available()
        {
            _issueFile.ReleaseGroup = null;
            _namingConfig.StandardIssueFormat = "{Release Group}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("Newsarr");
        }

        [TestCase("{Issue Title}{-Release Group}", "City Sushi")]
        [TestCase("{Issue Title}{ Release Group}", "City Sushi")]
        [TestCase("{Issue Title}{ [Release Group]}", "City Sushi")]
        public void should_not_use_Newsarr_as_release_group_if_pattern_has_separator(string pattern, string expectedFileName)
        {
            _issueFile.ReleaseGroup = null;
            _namingConfig.StandardIssueFormat = pattern;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(expectedFileName);
        }

        [TestCase("0SEC")]
        [TestCase("2HD")]
        [TestCase("IMMERSE")]
        public void should_use_existing_casing_for_release_group(string releaseGroup)
        {
            _issueFile.ReleaseGroup = releaseGroup;
            _namingConfig.StandardIssueFormat = "{Release Group}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(releaseGroup);
        }

        [TestCase("en-US")]
        [TestCase("fr-FR")]
        [TestCase("az")]
        [TestCase("tr-TR")]
        public void should_replace_all_tokens_for_different_cultures(string culture)
        {
            var oldCulture = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);

                _issueFile.ReleaseGroup = null;

                GivenMediaInfoModel(audioLanguages: "eng/deu");

                _namingConfig.StandardIssueFormat = "{MediaInfo AudioLanguages}";

                Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                       .Should().Be("[EN+DE]");
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = oldCulture;
            }
        }

        [TestCase("eng", "")]
        [TestCase("eng/deu", "[EN+DE]")]
        public void should_format_audio_languages(string audioLanguages, string expected)
        {
            _issueFile.ReleaseGroup = null;

            GivenMediaInfoModel(audioLanguages: audioLanguages);

            _namingConfig.StandardIssueFormat = "{MediaInfo AudioLanguages}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(expected);
        }

        [TestCase("eng", "[EN]")]
        [TestCase("eng/deu", "[EN+DE]")]
        public void should_format_audio_languages_all(string audioLanguages, string expected)
        {
            _issueFile.ReleaseGroup = null;

            GivenMediaInfoModel(audioLanguages: audioLanguages);

            _namingConfig.StandardIssueFormat = "{MediaInfo AudioLanguagesAll}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(expected);
        }

        [TestCase("eng/deu", "", "[EN+DE]")]
        [TestCase("eng/nld/deu", "", "[EN+NL+DE]")]
        [TestCase("eng/deu", ":DE", "[DE]")]
        [TestCase("eng/nld/deu", ":EN+NL", "[EN+NL]")]
        [TestCase("eng/nld/deu", ":NL+EN", "[NL+EN]")]
        [TestCase("eng/nld/deu", ":-NL", "[EN+DE]")]
        [TestCase("eng/nld/deu", ":DE+", "[DE+-]")]
        [TestCase("eng/nld/deu", ":DE+NO.", "[DE].")]
        [TestCase("eng/nld/deu", ":-EN-", "[NL+DE]-")]
        public void should_format_subtitle_languages_all(string subtitleLanguages, string format, string expected)
        {
            _issueFile.ReleaseGroup = null;

            GivenMediaInfoModel(subtitles: subtitleLanguages);

            _namingConfig.StandardIssueFormat = "{MediaInfo SubtitleLanguages" + format + "}End";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(expected + "End");
        }

        [TestCase(HdrFormat.None, "South.Park.S15E06.City.Sushi")]
        [TestCase(HdrFormat.Hlg10, "South.Park.S15E06.City.Sushi.HDR")]
        [TestCase(HdrFormat.Hdr10, "South.Park.S15E06.City.Sushi.HDR")]
        public void should_include_hdr_for_mediainfo_videodynamicrange_with_valid_properties(HdrFormat hdrFormat, string expectedName)
        {
            _namingConfig.StandardIssueFormat =
                "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}.{MediaInfo VideoDynamicRange}";

            GivenMediaInfoModel(hdrFormat: hdrFormat);

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                .Should().Be(expectedName);
        }

        [Test]
        public void should_update_media_info_if_token_configured_and_revision_is_old()
        {
            _namingConfig.StandardIssueFormat =
                "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}.{MediaInfo VideoDynamicRange}";

            GivenMediaInfoModel(schemaRevision: 3);

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile);

            Mocker.GetMock<IUpdateMediaInfo>().Verify(v => v.Update(_issueFile, _newspaper), Times.Once());
        }

        [Test]
        public void should_not_update_media_info_if_no_newspaper_path_available()
        {
            _namingConfig.StandardIssueFormat =
                "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}.{MediaInfo VideoDynamicRange}";

            GivenMediaInfoModel(schemaRevision: 3);
            _newspaper.Path = null;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile);

            Mocker.GetMock<IUpdateMediaInfo>().Verify(v => v.Update(_issueFile, _newspaper), Times.Never());
        }

        [Test]
        public void should_not_update_media_info_if_token_not_configured_and_revision_is_old()
        {
            _namingConfig.StandardIssueFormat =
                "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}";

            GivenMediaInfoModel(schemaRevision: 3);

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile);

            Mocker.GetMock<IUpdateMediaInfo>().Verify(v => v.Update(_issueFile, _newspaper), Times.Never());
        }

        [Test]
        public void should_not_update_media_info_if_token_configured_and_revision_is_current()
        {
            _namingConfig.StandardIssueFormat =
                "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}.{MediaInfo VideoDynamicRange}";

            GivenMediaInfoModel(schemaRevision: 5);

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile);

            Mocker.GetMock<IUpdateMediaInfo>().Verify(v => v.Update(_issueFile, _newspaper), Times.Never());
        }

        [Test]
        public void should_not_update_media_info_if_token_configured_and_revision_is_newer()
        {
            _namingConfig.StandardIssueFormat =
                "{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}.{MediaInfo VideoDynamicRange}";

            GivenMediaInfoModel(schemaRevision: 8);

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile);

            Mocker.GetMock<IUpdateMediaInfo>().Verify(v => v.Update(_issueFile, _newspaper), Times.Never());
        }

        [TestCase("{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}.{MediaInfo VideoDynamicRange}")]
        [TestCase("{Newspaper.Title}.S{season:00}E{issue:00}.{Issue.Title}.{MediaInfo.VideoDynamicRange}")]
        public void should_use_updated_media_info_if_token_configured_and_revision_is_old(string standardIssueFormat)
        {
            _namingConfig.StandardIssueFormat = standardIssueFormat;

            GivenMediaInfoModel(schemaRevision: 3);

            Mocker.GetMock<IUpdateMediaInfo>()
                .Setup(u => u.Update(_issueFile, _newspaper))
                .Callback((IssueFile e, Newspaper s) => e.MediaInfo = new MediaInfoModel
                {
                    VideoFormat = "AVC",
                    AudioStreams =
                    [
                        new MediaInfoAudioStreamModel
                        {
                            Format = "dts",
                            Channels = 6,
                            Language = "eng",
                        },
                    ],
                    SubtitleStreams =
                    [
                        new MediaInfoSubtitleStreamModel { Language = "eng" },
                        new MediaInfoSubtitleStreamModel { Language = "esp" },
                        new MediaInfoSubtitleStreamModel { Language = "ita" },
                    ],
                    VideoBitDepth = 10,
                    VideoColourPrimaries = "bt2020",
                    VideoTransferCharacteristics = "PQ",
                    VideoHdrFormat = HdrFormat.Pq10,
                    SchemaRevision = 5
                });

            var result = Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile);

            result.Should().EndWith("HDR");
        }

        [Test]
        public void should_replace_release_hash_with_stored_hash()
        {
            _namingConfig.StandardIssueFormat = "{Release Hash}";

            _issueFile.ReleaseHash = "ABCDEFGH";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("ABCDEFGH");
        }

        [Test]
        public void should_replace_null_release_hash_with_empty_string()
        {
            _namingConfig.StandardIssueFormat = "{Release Hash}";

            _issueFile.ReleaseHash = null;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be(string.Empty);
        }

        [Test]
        public void should_maintain_ellipsis_in_naming_format()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper.Title}.S{season:00}.E{issue:00}...{Issue.CleanTitle}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                .Should().Be("South.Park.S15.E06...City.Sushi");
        }

        private void GivenMediaInfoModel(string videoCodec = "h264",
                                         string audioCodec = "dts",
                                         int audioChannels = 6,
                                         int videoBitDepth = 8,
                                         HdrFormat hdrFormat = HdrFormat.None,
                                         string audioLanguages = "eng",
                                         string subtitles = "eng/spa/ita",
                                         int schemaRevision = 5)
        {
            _issueFile.MediaInfo = new MediaInfoModel
            {
                VideoFormat = videoCodec,
                AudioStreams = audioLanguages.Split('/')
                    .Select(language => new MediaInfoAudioStreamModel
                    {
                        Format = audioCodec,
                        Channels = audioChannels,
                        Language = language,
                    }).ToList(),
                SubtitleStreams = subtitles.Split('/')
                    .Select(language => new MediaInfoSubtitleStreamModel
                    {
                        Language = language
                    }).ToList(),
                VideoBitDepth = videoBitDepth,
                VideoHdrFormat = hdrFormat,
                SchemaRevision = schemaRevision
            };
        }
    }
}
