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
    public class ColonReplacementFixture : CoreTest<FileNameBuilder>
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
                    .With(s => s.Title = "CSI: Vegas")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameIssues = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _issue1 = Builder<Issue>.CreateNew()
                            .With(e => e.Title = "What Happens in Vegas")
                            .With(e => e.SeasonNumber = 1)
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

        [Test]
        public void should_replace_colon_followed_by_space_with_space_dash_space_by_default()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title}";

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                   .Should().Be("CSI - Vegas");
        }

        [TestCase("CSI: Vegas", ColonReplacementFormat.Smart, "CSI - Vegas")]
        [TestCase("CSI: Vegas", ColonReplacementFormat.Dash, "CSI- Vegas")]
        [TestCase("CSI: Vegas", ColonReplacementFormat.Delete, "CSI Vegas")]
        [TestCase("CSI: Vegas", ColonReplacementFormat.SpaceDash, "CSI - Vegas")]
        [TestCase("CSI: Vegas", ColonReplacementFormat.SpaceDashSpace, "CSI - Vegas")]
        public void should_replace_colon_followed_by_space_with_expected_result(string newspaperName, ColonReplacementFormat replacementFormat, string expected)
        {
            _newspaper.Title = newspaperName;
            _namingConfig.StandardIssueFormat = "{Newspaper Title}";
            _namingConfig.ColonReplacementFormat = replacementFormat;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                .Should().Be(expected);
        }

        [TestCase("Newspaper:Title", ColonReplacementFormat.Smart, "Newspaper-Title")]
        [TestCase("Newspaper:Title", ColonReplacementFormat.Dash, "Newspaper-Title")]
        [TestCase("Newspaper:Title", ColonReplacementFormat.Delete, "NewspaperTitle")]
        [TestCase("Newspaper:Title", ColonReplacementFormat.SpaceDash, "Newspaper -Title")]
        [TestCase("Newspaper:Title", ColonReplacementFormat.SpaceDashSpace, "Newspaper - Title")]
        public void should_replace_colon_with_expected_result(string newspaperName, ColonReplacementFormat replacementFormat, string expected)
        {
            _newspaper.Title = newspaperName;
            _namingConfig.StandardIssueFormat = "{Newspaper Title}";
            _namingConfig.ColonReplacementFormat = replacementFormat;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                .Should().Be(expected);
        }

        [TestCase("Newspaper: Title", ColonReplacementFormat.Custom, "\ua789", "Newspaper\ua789 Title")]
        [TestCase("Newspaper: Title", ColonReplacementFormat.Custom, "∶", "Newspaper∶ Title")]
        public void should_replace_colon_with_custom_format(string newspaperName, ColonReplacementFormat replacementFormat, string customFormat, string expected)
        {
            _newspaper.Title = newspaperName;
            _namingConfig.StandardIssueFormat = "{Newspaper Title}";
            _namingConfig.ColonReplacementFormat = replacementFormat;
            _namingConfig.CustomColonReplacementFormat = customFormat;

            Subject.BuildFileName(new List<Issue> { _issue1 }, _newspaper, _issueFile)
                .Should().Be(expected);
        }
    }
}
