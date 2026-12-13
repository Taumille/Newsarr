using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class RepackSpecificationFixture : CoreTest<RepackSpecification>
    {
        private ParsedIssueInfo _parsedIssueInfo;
        private List<Issue> _issues;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();

            _parsedIssueInfo = Builder<ParsedIssueInfo>.CreateNew()
                                                           .With(p => p.Quality = new QualityModel(Quality.SDTV,
                                                               new Revision(2, 0, false)))
                                                           .With(p => p.ReleaseGroup = "Newsarr")
                                                           .Build();

            _issues = Builder<Issue>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.IssueFileId = 0)
                                        .BuildList();
        }

        [Test]
        public void should_return_true_if_it_is_not_a_repack()
        {
            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(e => e.ParsedIssueInfo = _parsedIssueInfo)
                                                      .With(e => e.Issues = _issues)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_there_are_is_no_issue_file()
        {
            _parsedIssueInfo.Quality.Revision.IsRepack = true;

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(e => e.ParsedIssueInfo = _parsedIssueInfo)
                                                      .With(e => e.Issues = _issues)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_is_a_repack_for_a_different_quality()
        {
            _parsedIssueInfo.Quality.Revision.IsRepack = true;
            _issues.First().IssueFileId = 1;
            _issues.First().IssueFile = Builder<IssueFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.DVD))
                                                                .With(e => e.ReleaseGroup = "Newsarr")
                                                                .Build();

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(e => e.ParsedIssueInfo = _parsedIssueInfo)
                                                      .With(e => e.Issues = _issues)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_is_a_repack_for_existing_file()
        {
            _parsedIssueInfo.Quality.Revision.IsRepack = true;
            _issues.First().IssueFileId = 1;
            _issues.First().IssueFile = Builder<IssueFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "Newsarr")
                                                                .Build();

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(e => e.ParsedIssueInfo = _parsedIssueInfo)
                                                      .With(e => e.Issues = _issues)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_is_a_repack_for_a_different_file()
        {
            _parsedIssueInfo.Quality.Revision.IsRepack = true;
            _issues.First().IssueFileId = 1;
            _issues.First().IssueFile = Builder<IssueFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "NotNewsarr")
                                                                .Build();

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(e => e.ParsedIssueInfo = _parsedIssueInfo)
                                                      .With(e => e.Issues = _issues)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_release_group_for_existing_file_is_unknown()
        {
            _parsedIssueInfo.Quality.Revision.IsRepack = true;
            _issues.First().IssueFileId = 1;
            _issues.First().IssueFile = Builder<IssueFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "")
                                                                .Build();

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(e => e.ParsedIssueInfo = _parsedIssueInfo)
                                                      .With(e => e.Issues = _issues)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_release_group_for_release_is_unknown()
        {
            _parsedIssueInfo.Quality.Revision.IsRepack = true;
            _parsedIssueInfo.ReleaseGroup = null;

            _issues.First().IssueFileId = 1;
            _issues.First().IssueFile = Builder<IssueFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "Newsarr")
                                                                .Build();

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(e => e.ParsedIssueInfo = _parsedIssueInfo)
                                                      .With(e => e.Issues = _issues)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_repacks_are_not_preferred()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.DoNotPrefer);

            _parsedIssueInfo.Quality.Revision.IsRepack = true;
            _issues.First().IssueFileId = 1;
            _issues.First().IssueFile = Builder<IssueFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "Newsarr")
                                                                .Build();

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(e => e.ParsedIssueInfo = _parsedIssueInfo)
                                                      .With(e => e.Issues = _issues)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_repack_but_auto_download_repacks_is_true()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.PreferAndUpgrade);

            _parsedIssueInfo.Quality.Revision.IsRepack = true;
            _issues.First().IssueFileId = 1;
            _issues.First().IssueFile = Builder<IssueFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "Newsarr")
                                                                .Build();

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(e => e.ParsedIssueInfo = _parsedIssueInfo)
                                                      .With(e => e.Issues = _issues)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_repack_but_auto_download_repacks_is_false()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.DoNotUpgrade);

            _parsedIssueInfo.Quality.Revision.IsRepack = true;
            _issues.First().IssueFileId = 1;
            _issues.First().IssueFile = Builder<IssueFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.SDTV))
                                                                .With(e => e.ReleaseGroup = "Newsarr")
                                                                .Build();

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(e => e.ParsedIssueInfo = _parsedIssueInfo)
                                                      .With(e => e.Issues = _issues)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteIssue, new()).Accepted.Should().BeFalse();
        }
    }
}
