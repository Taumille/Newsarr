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
    public class ReplaceCharacterFixture : CoreTest<FileNameBuilder>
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
                    .With(s => s.Title = "South Park")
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

// { "\\", "/", "<", ">", "?", "*", ":", "|", "\"" };
//        { "+", "+", "", "", "!", "-", " -", "", "" };

        [TestCase("CSI: Crime Scene Investigation", "CSI - Crime Scene Investigation")]
        [TestCase("Code:Breaker", "Code-Breaker")]
        [TestCase("Back Slash\\", "Back Slash+")]
        [TestCase("Forward Slash/", "Forward Slash+")]
        [TestCase("Greater Than>", "Greater Than")]
        [TestCase("Less Than<", "Less Than")]
        [TestCase("Question Mark?", "Question Mark!")]
        [TestCase("Aster*sk", "Aster-sk")]
        [TestCase("Colon: Two Periods", "Colon - Two Periods")]
        [TestCase("Pipe|", "Pipe")]
        [TestCase("Quotes\"", "Quotes")]
        public void should_replace_illegal_characters(string title, string expected)
        {
            _newspaper.Title = title;
            _namingConfig.StandardIssueFormat = "{Newspaper Title}";

            Subject.BuildFileName(new List<Issue> { _issue }, _newspaper, _issueFile)
                   .Should().Be(expected);
        }
    }
}
