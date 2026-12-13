using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download
{
    [TestFixture]
    public class RedownloadFailedDownloadServiceFixture : CoreTest<RedownloadFailedDownloadService>
    {
        private List<Issue> _issues;

        [SetUp]
        public void Setup()
        {
            _issues = Enumerable.Range(1, 6)
                .Select(e => new Issue { Id = e, NewspaperId = 1, IssueNumber = e })
                .ToList();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoRedownloadFailed)
                  .Returns(true);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssues(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => _issues.Where(e => ids.Contains(e.Id)).ToList());
        }

        private void GivenFailedDownload(IEnumerable<Issue> issues)
        {
            Subject.Handle(new DownloadFailedEvent
            {
                NewspaperId = 1,
                IssueIds = issues.Select(e => e.Id).ToList()
            });
        }

        private void VerifyIssueSearch(IEnumerable<Issue> issues)
        {
            var issueIds = issues.Select(e => e.Id).ToList();

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.Is<IssueSearchCommand>(c => c.IssueIds.SequenceEqual(issueIds)), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        private void VerifyNoIssueSearch()
        {
            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.IsAny<IssueSearchCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        [Test]
        public void should_not_search_if_auto_redownload_is_disabled()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoRedownloadFailed)
                  .Returns(false);

            GivenFailedDownload(_issues);

            VerifyNoIssueSearch();
        }

        [Test]
        public void should_search_for_issue_if_download_contained_one_issue()
        {
            var issues = _issues.Take(1).ToList();

            GivenFailedDownload(issues);

            VerifyIssueSearch(issues);
        }

        [Test]
        public void should_search_for_issues_if_download_contained_multiple_issues()
        {
            var issues = _issues.Take(3).ToList();

            GivenFailedDownload(issues);

            VerifyIssueSearch(issues);
        }
    }
}
