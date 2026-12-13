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
    public class OriginalTitleFixture : CoreTest<FileNameBuilder>
    {
        private Newspaper _newspaper;
        private Issue _issue;
        private IssueFile _issueFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>
                    .CreateNew()
                    .With(s => s.Title = "My Newspaper")
                    .Build();

            _issue = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.SeasonNumber = 15)
                            .With(e => e.IssueNumber = 6)
                            .With(e => e.AbsoluteIssueNumber = 100)
                            .Build();

            _issueFile = new IssueFile { Id = 5, Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "NewsarrTest" };

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameIssues = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [Test]
        public void should_include_original_title_if_not_current_file_name()
        {
            _issueFile.SceneName = "my.newspaper.s15e06";
            _issueFile.RelativePath = "My Newspaper - S15E06 - City Sushi";
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {[Original Title]}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("My Newspaper - S15E06 - City Sushi [my.newspaper.s15e06]");
        }

        [Test]
        public void should_include_current_filename_if_not_renaming_files()
        {
            _issueFile.SceneName = "my.newspaper.s15e06";
            _namingConfig.RenameIssues = false;

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("my.newspaper.s15e06");
        }

        [Test]
        public void should_include_current_filename_if_not_including_season_and_issue_tokens_for_standard_newspaper()
        {
            _issueFile.RelativePath = "My Newspaper - S15E06 - City Sushi";
            _namingConfig.StandardIssueFormat = "{Original Title} {Quality Title}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("My Newspaper - S15E06 - City Sushi HDTV-720p");
        }

        [Test]
        public void should_include_current_filename_if_not_including_air_date_token_for_daily_newspaper()
        {
            _newspaper.NewspaperType = NewspaperTypes.Daily;
            _issue.AirDate = "2022-04-28";
            _issueFile.RelativePath = "My Newspaper - 2022-04-28 - City Sushi";
            _namingConfig.DailyIssueFormat = "{Original Title} {Quality Title}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("My Newspaper - 2022-04-28 - City Sushi HDTV-720p");
        }

        [Test]
        public void should_include_current_filename_if_not_including_absolute_issue_number_token_for_anime_newspaper()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _issue.AbsoluteIssueNumber = 123;
            _issueFile.RelativePath = "My Newspaper - 123 - City Sushi";
            _namingConfig.AnimeIssueFormat = "{Original Title} {Quality Title}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("My Newspaper - 123 - City Sushi HDTV-720p");
        }

        [Test]
        public void should_not_include_current_filename_if_including_season_and_issue_tokens_for_standard_newspaper()
        {
            _issueFile.RelativePath = "My Newspaper - S15E06 - City Sushi";
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} {[Original Title]}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("My Newspaper - S15E06");
        }

        [Test]
        public void should_not_include_current_filename_if_including_air_date_token_for_daily_newspaper()
        {
            _newspaper.NewspaperType = NewspaperTypes.Daily;
            _issue.AirDate = "2022-04-28";
            _issueFile.RelativePath = "My Newspaper - 2022-04-28 - City Sushi";
            _namingConfig.DailyIssueFormat = "{Newspaper Title} - {Air-Date} {[Original Title]}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("My Newspaper - 2022-04-28");
        }

        [Test]
        public void should_not_include_current_filename_if_including_absolute_issue_number_token_for_anime_newspaper()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _issue.AbsoluteIssueNumber = 123;
            _issueFile.RelativePath = "My Newspaper - 123 - City Sushi";
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {absolute:00} {[Original Title]}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("My Newspaper - 123");
        }

        [Test]
        public void should_include_current_filename_for_new_file_if_including_season_and_issue_tokens_for_standard_newspaper()
        {
            _issueFile.Id = 0;
            _issueFile.RelativePath = "My Newspaper - S15E06 - City Sushi";
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} {[Original Title]}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("My Newspaper - S15E06 [My Newspaper - S15E06 - City Sushi]");
        }

        [Test]
        public void should_include_current_filename_for_new_file_if_including_air_date_token_for_daily_newspaper()
        {
            _newspaper.NewspaperType = NewspaperTypes.Daily;
            _issue.AirDate = "2022-04-28";
            _issueFile.Id = 0;
            _issueFile.RelativePath = "My Newspaper - 2022-04-28 - City Sushi";
            _namingConfig.DailyIssueFormat = "{Newspaper Title} - {Air-Date} {[Original Title]}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("My Newspaper - 2022-04-28 [My Newspaper - 2022-04-28 - City Sushi]");
        }

        [Test]
        public void should_include_current_filename_for_new_file_if_including_absolute_issue_number_token_for_anime_newspaper()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _issue.AbsoluteIssueNumber = 123;
            _issueFile.Id = 0;
            _issueFile.RelativePath = "My Newspaper - 123 - City Sushi";
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} - {absolute:00} {[Original Title]}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("My Newspaper - 123 [My Newspaper - 123 - City Sushi]");
        }
    }
}
