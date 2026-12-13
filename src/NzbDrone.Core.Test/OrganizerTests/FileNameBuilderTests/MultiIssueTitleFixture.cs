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

    public class MultiIssueTitleFixture : CoreTest<FileNameBuilder>
    {
        private Newspaper _newspaper;
        private Issue _issue1;
        private Issue _issue2;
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
                            .With(e => e.Title = "Issue Title")
                            .With(e => e.SeasonNumber = 15)
                            .With(e => e.IssueNumber = 6)
                            .With(e => e.AbsoluteIssueNumber = 100)
                            .Build();

            _issue2 = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "Issue Title")
                            .With(e => e.SeasonNumber = 15)
                            .With(e => e.IssueNumber = 7)
                            .With(e => e.AbsoluteIssueNumber = 101)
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

        [TestCase("Issue Title (1)", "Issue Title (2)")]
        [TestCase("Issue Title Part 1", "Issue Title Part 2")]
        [TestCase("Issue Title", "Issue Title: Part 2")]
        public void should_replace_Newspaper_space_Title(string firstTitle, string secondTitle)
        {
            _issue1.Title = firstTitle;
            _issue2.Title = secondTitle;

            _namingConfig.StandardIssueFormat = "{Issue Title} {Quality Full}";

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                   .Should().Be("Issue Title HDTV-720p");
        }
    }
}
