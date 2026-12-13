using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.IssueImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport.Specifications
{
    [TestFixture]
    public class MatchesGrabSpecificationFixture : CoreTest<MatchesGrabSpecification>
    {
        private Issue _issue1;
        private Issue _issue2;
        private Issue _issue3;
        private LocalIssue _localIssue;
        private DownloadClientItem _downloadClientItem;

        [SetUp]
        public void Setup()
        {
            _issue1 = Builder<Issue>.CreateNew()
                .With(e => e.Id = 1)
                .Build();

            _issue2 = Builder<Issue>.CreateNew()
                .With(e => e.Id = 2)
                .Build();

            _issue3 = Builder<Issue>.CreateNew()
                .With(e => e.Id = 3)
                .Build();

            _localIssue = Builder<LocalIssue>.CreateNew()
                                                 .With(l => l.Path = @"C:\Test\Unsorted\Newspaper.Title.S01E01.720p.HDTV-Newsarr\S01E05.mkv".AsOsAgnostic())
                                                 .With(l => l.Issues = new List<Issue> { _issue1 })
                                                 .With(l => l.Release = null)
                                                 .Build();

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew().Build();
        }

        private void GivenHistoryForIssues(params Issue[] issues)
        {
            if (issues.Empty())
            {
                return;
            }

            var grabbedHistories = Builder<IssueHistory>.CreateListOfSize(issues.Length)
                .All()
                .With(h => h.EventType == IssueHistoryEventType.Grabbed)
                .BuildList();

            for (var i = 0; i < grabbedHistories.Count; i++)
            {
                grabbedHistories[i].IssueId = issues[i].Id;
            }

            _localIssue.Release = new GrabbedReleaseInfo(grabbedHistories);
        }

        [Test]
        public void should_be_accepted_for_existing_file()
        {
            _localIssue.ExistingFile = true;

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_no_download_client_item()
        {
            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_no_grabbed_release_info()
        {
            GivenHistoryForIssues();

            Subject.IsSatisfiedBy(_localIssue, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_issue_matches_single_grabbed_release_info()
        {
            GivenHistoryForIssues(_issue1);

            Subject.IsSatisfiedBy(_localIssue, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_issue_is_in_multi_issue_grabbed_release_info()
        {
            GivenHistoryForIssues(_issue1, _issue2);

            Subject.IsSatisfiedBy(_localIssue, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_rejected_if_file_issue_does_not_match_single_grabbed_release_info()
        {
            GivenHistoryForIssues(_issue2);

            Subject.IsSatisfiedBy(_localIssue, _downloadClientItem).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_issue_is_not_in_multi_issue_grabbed_release_info()
        {
            GivenHistoryForIssues(_issue2, _issue3);

            Subject.IsSatisfiedBy(_localIssue, _downloadClientItem).Accepted.Should().BeFalse();
        }
    }
}
