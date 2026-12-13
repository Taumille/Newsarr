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
    public class AbsoluteIssueFormatFixture : CoreTest<FileNameBuilder>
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
                    .With(s => s.NewspaperType = NewspaperTypes.Anime)
                    .With(s => s.Title = "Anime Newspaper")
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
        public void should_use_standard_format_if_absolute_format_requires_absolute_issue_number_and_it_is_missing()
        {
            _issue.AbsoluteIssueNumber = null;
            _namingConfig.StandardIssueFormat = "{Newspaper Title} S{season:00}E{issue:00}";
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} {absolute:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("Anime Newspaper S15E06");
        }

        [Test]
        public void should_use_absolute_format_if_absolute_format_requires_absolute_issue_number_and_it_is_available()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} S{season:00}E{issue:00}";
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} {absolute:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("Anime Newspaper 100 [NewsarrTest]");
        }

        [Test]
        public void should_use_absolute_format_if_absolute_format_does_not_require_absolute_issue_number_and_it_is_not_available()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} S{season:00}E{issue:00}";
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} S{season:00}E{issue:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("Anime Newspaper S15E06 [NewsarrTest]");
        }

        [Test]
        public void should_use_standard_format_without_absolute_numbering_if_absolute_format_requires_absolute_issue_number_and_it_is_missing()
        {
            _issue.AbsoluteIssueNumber = null;
            _namingConfig.StandardIssueFormat = "{Newspaper Title} S{season:00}E{issue:00} - {absolute:00}";
            _namingConfig.AnimeIssueFormat = "{Newspaper Title} {absolute:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                .Should().Be("Anime Newspaper S15E06");
        }
    }
}
