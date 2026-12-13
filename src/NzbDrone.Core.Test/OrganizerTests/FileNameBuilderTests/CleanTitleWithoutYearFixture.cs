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
    public class CleanTitleWithoutYearFixture : CoreTest<FileNameBuilder>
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
                    .Build();

            _issue = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.SeasonNumber = 15)
                            .With(e => e.IssueNumber = 6)
                            .With(e => e.AbsoluteIssueNumber = 100)
                            .Build();

            _issueFile = new IssueFile { Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "NewsarrTest" };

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

        [TestCase("The Mist", 2018, "The Mist")]
        [TestCase("The Rat Pack (A&E)", 1999, "The Rat Pack AandE")]
        [TestCase("The Climax: I (Almost) Got Away With It (2016)", 2016, "The Climax I Almost Got Away With It")]
        [TestCase("The Newspaper Title's (2016)", 2016, "The Newspaper Titles")]
        [TestCase("The Newspaper Title's", 2016, "The Newspaper Title's")]
        public void should_get_expected_title_back(string title, int year, string expected)
        {
            _newspaper.Title = title;
            _newspaper.Year = year;
            _namingConfig.StandardIssueFormat = "{Newspaper CleanTitleWithoutYear}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be(expected);
        }

        [Test]
        public void should_not_include_0_for_year()
        {
            _newspaper.Title = "The Alienist";
            _newspaper.Year = 0;
            _namingConfig.StandardIssueFormat = "{Newspaper CleanTitleWithoutYear}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be("The Alienist");
        }
    }
}
