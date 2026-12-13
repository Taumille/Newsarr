using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class RequiresIssueTitleFixture : CoreTest<FileNameBuilder>
    {
        private Newspaper _newspaper;
        private Issue _issue;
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

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameIssues = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [Test]
        public void should_return_false_when_issue_title_is_not_part_of_the_pattern()
        {
            _namingConfig.StandardIssueFormat = "{Newspaper Title} S{season:00}E{issue:00}";
            Subject.RequiresIssueTitle(_newspaper, new List<Issue> { _issue }).Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_renaming_issues_is_off()
        {
            _namingConfig.RenameIssues = false;
            Subject.RequiresIssueTitle(_newspaper, new List<Issue> { _issue }).Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_issue_title_is_part_of_the_pattern()
        {
            Subject.RequiresIssueTitle(_newspaper, new List<Issue> { _issue }).Should().BeTrue();
        }
    }
}
