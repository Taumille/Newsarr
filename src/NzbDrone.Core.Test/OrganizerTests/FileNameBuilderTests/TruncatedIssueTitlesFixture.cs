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

    public class TruncatedIssueTitlesFixture : CoreTest<FileNameBuilder>
    {
        private Newspaper _newspaper;
        private List<Issue> _issues;
        private IssueFile _issueFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>
                    .CreateNew()
                    .With(s => s.Title = "Newspaper Title")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.MultiIssueStyle = 0;
            _namingConfig.RenameIssues = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _issues = new List<Issue>
                        {
                            Builder<Issue>.CreateNew()
                                            .With(e => e.Title = "Issue Title 1")
                                            .With(e => e.SeasonNumber = 1)
                                            .With(e => e.IssueNumber = 1)
                                            .Build(),

                            Builder<Issue>.CreateNew()
                                            .With(e => e.Title = "Another Issue Title")
                                            .With(e => e.SeasonNumber = 1)
                                            .With(e => e.IssueNumber = 2)
                                            .Build(),

                            Builder<Issue>.CreateNew()
                                            .With(e => e.Title = "Yet Another Issue Title")
                                            .With(e => e.SeasonNumber = 1)
                                            .With(e => e.IssueNumber = 3)
                                            .Build(),

                            Builder<Issue>.CreateNew()
                                            .With(e => e.Title = "Yet Another Issue Title Take 2")
                                            .With(e => e.SeasonNumber = 1)
                                            .With(e => e.IssueNumber = 4)
                                            .Build(),

                            Builder<Issue>.CreateNew()
                                            .With(e => e.Title = "Yet Another Issue Title Take 3")
                                            .With(e => e.SeasonNumber = 1)
                                            .With(e => e.IssueNumber = 5)
                                            .Build(),

                            Builder<Issue>.CreateNew()
                                            .With(e => e.Title = "Yet Another Issue Title Take 4")
                                            .With(e => e.SeasonNumber = 1)
                                            .With(e => e.IssueNumber = 6)
                                            .Build(),

                            Builder<Issue>.CreateNew()
                                            .With(e => e.Title = "A Really Really Really Really Long Issue Title")
                                            .With(e => e.SeasonNumber = 1)
                                            .With(e => e.IssueNumber = 7)
                                            .Build()
                        };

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
        public void should_truncate_with_extension()
        {
            _newspaper.Title = "The Fantastic Life of Mr. Sisko";

            _issues[0].SeasonNumber = 2;
            _issues[0].IssueNumber = 18;
            _issues[0].Title = "This title has to be 197 characters in length, combined with the newspaper title, quality and issue number it becomes 254ish and the extension puts it above the 255 limit and triggers the truncation";
            _issueFile.Quality.Quality = Quality.Bluray1080p;
            _issues = _issues.Take(1).ToList();
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}";

            var result = Subject.BuildFileName(_issues, _newspaper, _issueFile, ".mkv");
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("The Fantastic Life of Mr. Sisko - S02E18 - This title has to be 197 characters in length, combined with the newspaper title, quality and issue number it becomes 254ish and the extension puts it above the 255 limit and triggers the trun... Bluray-1080p.mkv");
        }

        [Test]
        public void should_truncate_with_ellipsis_between_first_and_last_issue_titles()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}";

            var result = Subject.BuildFileName(_issues, _newspaper, _issueFile);
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("Newspaper Title - S01E01-02-03-04-05-06-07 - Issue Title 1...A Really Really Really Really Long Issue Title HDTV-720p");
        }

        [Test]
        public void should_truncate_with_ellipsis_if_only_first_issue_title_fits()
        {
            _newspaper.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes";
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}";

            var result = Subject.BuildFileName(_issues, _newspaper, _issueFile);
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes - S01E01-02-03-04-05-06-07 - Issue Title 1... HDTV-720p");
        }

        [Test]
        public void should_truncate_first_issue_title_with_ellipsis_if_only_partially_fits()
        {
            _newspaper.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}";

            var result = Subject.BuildFileName(new List<Issue> { _issues.First() }, _newspaper, _issueFile);
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - S01E01 - Issue Title 1 HDTV-720p");
        }

        [Test]
        public void should_truncate_titles_measuring_newspaper_title_bytes()
        {
            _newspaper.Title = "Lor\u00E9m ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}";

            var result = Subject.BuildFileName(new List<Issue> { _issues.First() }, _newspaper, _issueFile);
            result.GetByteCount().Should().BeLessOrEqualTo(255);

            result.Should().Be("Lor\u00E9m ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - S01E01 - Issue Tit... HDTV-720p");
        }

        [Test]
        public void should_truncate_titles_measuring_issue_title_bytes()
        {
            _newspaper.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}";

            _issues.First().Title = "Episod\u00E9 Title";

            var result = Subject.BuildFileName(new List<Issue> { _issues.First() }, _newspaper, _issueFile);
            result.GetByteCount().Should().BeLessOrEqualTo(255);

            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - S01E01 - Episod\u00E9 T... HDTV-720p");
        }

        [Test]
        public void should_truncate_titles_measuring_issue_title_bytes_middle()
        {
            _newspaper.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}";

            _issues.First().Title = "Issue T\u00E9tle";

            var result = Subject.BuildFileName(new List<Issue> { _issues.First() }, _newspaper, _issueFile);
            result.GetByteCount().Should().BeLessOrEqualTo(255);

            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - S01E01 - Issue T\u00E9tle HDTV-720p");
        }
    }
}
