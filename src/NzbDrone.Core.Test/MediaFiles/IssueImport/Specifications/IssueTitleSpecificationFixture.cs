using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.MediaFiles.IssueImport.Specifications;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport.Specifications
{
    [TestFixture]
    public class IssueTitleSpecificationFixture : CoreTest<IssueTitleSpecification>
    {
        private Newspaper _newspaper;
        private LocalIssue _localIssue;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.NewspaperType = NewspaperTypes.Standard)
                                     .With(s => s.Path = @"C:\Test\TV\30 Rock".AsOsAgnostic())
                                     .Build();

            var issues = Builder<Issue>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.SeasonNumber = 1)
                                           .With(e => e.AirDateUtc = DateTime.UtcNow)
                                           .Build()
                                           .ToList();

            _localIssue = new LocalIssue
                                {
                                    Path = @"C:\Test\Unsorted\30 Rock\30.rock.s01e01.avi".AsOsAgnostic(),
                                    Issues = issues,
                                    Newspaper = _newspaper
                                };

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresIssueTitle(_newspaper, issues))
                  .Returns(true);
        }

        [Test]
        public void should_reject_when_title_is_null()
        {
            _localIssue.Issues.First().Title = null;

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_when_title_is_TBA()
        {
            _localIssue.Issues.First().Title = "TBA";

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_file_is_in_newspaper_folder()
        {
            _localIssue.ExistingFile = true;
            _localIssue.Issues.First().Title = "TBA";

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_did_not_air_recently_but_title_is_TBA()
        {
            _localIssue.Issues.First().AirDateUtc = DateTime.UtcNow.AddDays(-7);
            _localIssue.Issues.First().Title = "TBA";

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_issue_title_is_not_required()
        {
            _localIssue.Issues.First().Title = "TBA";

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresIssueTitle(_newspaper, _localIssue.Issues))
                  .Returns(false);

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_issue_title_is_never_required()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.IssueTitleRequired)
                  .Returns(IssueTitleRequiredType.Never);

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_issue_title_is_required_for_bulk_season_releases_and_not_bulk_season()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.IssueTitleRequired)
                  .Returns(IssueTitleRequiredType.BulkSeasonReleases);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssuesBySeason(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Issue>.CreateListOfSize(5).BuildList());

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_issue_title_is_required_for_bulk_season_releases()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.IssueTitleRequired)
                  .Returns(IssueTitleRequiredType.BulkSeasonReleases);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssuesBySeason(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Issue>.CreateListOfSize(5)
                                           .All()
                                           .With(e => e.AirDateUtc == _localIssue.Issues.First().AirDateUtc)
                                           .BuildList());

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_if_issue_title_is_required_for_bulk_season_releases_and_it_is_missing()
        {
            _localIssue.Issues.First().Title = "TBA";

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.IssueTitleRequired)
                  .Returns(IssueTitleRequiredType.BulkSeasonReleases);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssuesBySeason(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Issue>.CreateListOfSize(5)
                                           .All()
                                           .With(e => e.AirDateUtc = _localIssue.Issues.First().AirDateUtc)
                                           .BuildList());

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_if_issue_title_is_required_for_bulk_season_releases_and_some_issues_do_not_have_air_date()
        {
            _localIssue.Issues.First().Title = "TBA";

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.IssueTitleRequired)
                  .Returns(IssueTitleRequiredType.BulkSeasonReleases);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssuesBySeason(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Issue>.CreateListOfSize(5)
                                           .All()
                                           .With(e => e.Title  = "TBA")
                                           .With(e => e.AirDateUtc = null)
                                           .TheFirst(1)
                                           .With(e => e.AirDateUtc = _localIssue.Issues.First().AirDateUtc)
                                           .BuildList());

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }
    }
}
