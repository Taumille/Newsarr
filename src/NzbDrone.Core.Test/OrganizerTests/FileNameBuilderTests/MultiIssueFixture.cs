using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]

    public class MultiIssueFixture : CoreTest<FileNameBuilder>
    {
        private Newspaper _newspaper;
        private Issue _issue1;
        private Issue _issue2;
        private Issue _issue3;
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

            _issue2 = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.SeasonNumber = 15)
                            .With(e => e.IssueNumber = 7)
                            .With(e => e.AbsoluteIssueNumber = 101)
                            .Build();

            _issue3 = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.SeasonNumber = 15)
                            .With(e => e.IssueNumber = 8)
                            .With(e => e.AbsoluteIssueNumber = 102)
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

        [Test]
        public void should_replace_Newspaper_space_Title()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park");
        }

        [Test]
        public void should_format_extend_multi_issue_properly()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = 0;

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                .Should().Be("South Park - S15E06-07 - City Sushi");
        }

        [Test]
        public void should_format_duplicate_multi_issue_properly()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Duplicate;

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                .Should().Be("South Park - S15E06 - S15E07 - City Sushi");
        }

        [Test]
        public void should_format_repeat_multi_issue_properly()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Repeat;

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                .Should().Be("South Park - S15E06E07 - City Sushi");
        }

        [Test]
        public void should_format_scene_multi_issue_properly()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Scene;

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                .Should().Be("South Park - S15E06-E07 - City Sushi");
        }

        [Test]
        public void should_use_dash_as_separator_when_multi_issue_style_is_extend_for_anime()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {absolute:000} - {Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                   .Should().Be("South Park - 100-101 - City Sushi");
        }

        [Test]
        public void should_duplicate_absolute_pattern_when_multi_issue_style_is_duplicate()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Duplicate;
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {absolute:000} - {Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2, _issue3 }, _newspaper, _issueFile)
                   .Should().Be("South Park - 100 - 101 - 102 - City Sushi");
        }

        [Test]
        public void should_get_proper_filename_when_multi_issue_is_duplicated_and_bracket_follows_pattern()
        {
            _namingConfig.StandardIssueFormat =
                "{Newspaper Title} - S{season:00}E{issue:00} - ({Quality Title}, {MediaInfo Full}, {Release Group}) - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Duplicate;

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                   .Should().Be("South Park - S15E06 - S15E07 - (HDTV-720p, , NewsarrTest) - City Sushi");
        }

        [Test]
        public void should_format_range_multi_issue_properly()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Range;

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2, _issue3 }, _newspaper, _issueFile)
                .Should().Be("South Park - S15E06-08 - City Sushi");
        }

        [Test]
        public void should_format_range_multi_issue_anime_properly()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Range;
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {absolute:000} - {Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2, _issue3 }, _newspaper, _issueFile)
                   .Should().Be("South Park - 100-102 - City Sushi");
        }

        [Test]
        public void should_format_repeat_multi_issue_anime_properly()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Repeat;
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {absolute:000} - {Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2, _issue3 }, _newspaper, _issueFile)
                   .Should().Be("South Park - 100-101-102 - City Sushi");
        }

        [Test]
        public void should_format_single_issue_with_range_multi_issue_properly()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Range;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                .Should().Be("South Park - S15E06 - City Sushi");
        }

        [Test]
        public void should_format_single_anime_issue_with_range_multi_issue_properly()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Range;
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {absolute:000} - {Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park - 100 - City Sushi");
        }

        [Test]
        public void should_default_to_dash_when_serparator_is_not_set_for_absolute_number()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Duplicate;
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {season}x{issue:00} - [{absolute:000}] - {Issue Title} - {Quality Title}";

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                   .Should().Be("South Park - 15x06 - 15x07 - [100-101] - City Sushi - HDTV-720p");
        }

        [Test]
        public void should_format_prefixed_range_multi_issue_properly()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.PrefixedRange;

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2, _issue3 }, _newspaper, _issueFile)
                .Should().Be("South Park - S15E06-E08 - City Sushi");
        }

        [Test]
        public void should_format_prefixed_range_multi_issue_anime_properly()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.MultiIssueStyle = MultiIssueStyle.PrefixedRange;
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {absolute:000} - {Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2, _issue3 }, _newspaper, _issueFile)
                   .Should().Be("South Park - 100-102 - City Sushi");
        }

        [Test]
        public void should_format_single_issue_with_prefixed_range_multi_issue_properly()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.PrefixedRange;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                .Should().Be("South Park - S15E06 - City Sushi");
        }

        [Test]
        public void should_format_single_anime_issue_with_prefixed_range_multi_issue_properly()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _namingConfig.MultiIssueStyle = MultiIssueStyle.PrefixedRange;
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {absolute:000} - {Issue Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("South Park - 100 - City Sushi");
        }

        [Test]
        public void should_format_prefixed_range_multi_issue_using_issue_separator()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - {season:0}x{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.PrefixedRange;

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2, _issue3 }, _newspaper, _issueFile)
                .Should().Be("South Park - 15x06-x08 - City Sushi");
        }

        [Test]
        public void should_format_range_multi_issue_wrapped_in_brackets()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} (S{season:00}E{issue:00}) {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Range;

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2, _issue3 }, _newspaper, _issueFile)
                .Should().Be("South Park (S15E06-08) City Sushi");
        }
    }
}
