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
    public class IssueTitleCollapseFixture : CoreTest<FileNameBuilder>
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

        [TestCase("Hey, Baby, What's Wrong (1)", "Hey, Baby, What's Wrong (2)", "Hey, Baby, What's Wrong")]
        [TestCase("Meet the Guys and Girls of Cycle 20 Part 1", "Meet the Guys and Girls of Cycle 20 Part 2", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 Part1", "Meet the Guys and Girls of Cycle 20 Part2", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 Part01", "Meet the Guys and Girls of Cycle 20 Part02", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 Part 01", "Meet the Guys and Girls of Cycle 20 Part 02", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 part 1", "Meet the Guys and Girls of Cycle 20 part 2", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 pt 1", "Meet the Guys and Girls of Cycle 20 pt 2", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 pt. 1", "Meet the Guys and Girls of Cycle 20 pt. 2", "Meet the Guys and Girls of Cycle 20")]
        public void should_collapse_issue_titles_when_issue_titles_are_the_same(string title1, string title2, string expected)
        {
            _namingConfig.StandardIssueFormat = "{Issue Title}";

            _issue1.Title = title1;
            _issue2.Title = title2;

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                   .Should().Be(expected);
        }

        [Test]
        public void should_not_collapse_issue_titles_when_issue_titles_are_not_the_same()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title}";
            _namingConfig.MultiIssueStyle = MultiIssueStyle.Scene;

            _issue1.Title = "Hello";
            _issue2.Title = "World";

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                   .Should().Be("South Park - S15E06-E07 - Hello + World");
        }

        [Test]
        public void should_not_collaspe_when_result_is_empty()
        {
            _namingConfig.StandardIssueFormat = "{Issue Title}";

            _issue1.Title = "Part 1";
            _issue2.Title = "Part 2";

            Subject.BuildFileName(new List<Issue> { _issue1, _issue2 }, _newspaper, _issueFile)
                   .Should().Be("Part 1 + Part 2");
        }
    }
}
