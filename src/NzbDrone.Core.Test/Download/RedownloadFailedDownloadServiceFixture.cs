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
            _issues = Enumerable.Range(1, 3)
                .SelectMany(s => Enumerable.Range(1, 2).Select(e => new Issue { Id = (s * 10) + e, NewspaperId = 1, SeasonNumber = s, IssueNumber = e }))
                .ToList();

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.AutoRedownloadFailed)
                  .Returns(true);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssues(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => _issues.Where(e => ids.Contains(e.Id)).ToList());

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssuesBySeason(1, It.IsAny<int>()))
                  .Returns<int, int>((_, seasonNumber) => _issues.Where(e => e.SeasonNumber == seasonNumber).ToList());
        }

        private void GivenFailedDownload(IEnumerable<Issue> issues)
        {
            Subject.Handle(new DownloadFailedEvent
            {
                NewspaperId = 1,
                IssueIds = issues.Select(e => e.Id).ToList()
            });
        }

        private void VerifySeasonSearch(int seasonNumber)
        {
            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.Is<SeasonSearchCommand>(c => c.NewspaperId == 1 && c.SeasonNumber == seasonNumber), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        private void VerifyIssueSearch(IEnumerable<Issue> issues)
        {
            var issueIds = issues.Select(e => e.Id).ToList();

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.Is<IssueSearchCommand>(c => c.IssueIds.SequenceEqual(issueIds)), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        private void VerifyNoSeasonSearch()
        {
            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.IsAny<SeasonSearchCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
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

            VerifyNoSeasonSearch();
            VerifyNoIssueSearch();
        }

        [Test]
        public void should_search_for_issue_if_download_contained_one_issue()
        {
            var issues = _issues.Take(1).ToList();

            GivenFailedDownload(issues);

            VerifyIssueSearch(issues);
            VerifyNoSeasonSearch();
        }

        [Test]
        public void should_search_for_season_if_download_contained_entire_season()
        {
            GivenFailedDownload(_issues.Where(e => e.SeasonNumber == 2));

            VerifySeasonSearch(2);
            VerifyNoIssueSearch();
        }

        [Test]
        public void should_search_for_issues_if_download_contained_part_of_a_season()
        {
            _issues.Add(new Issue { Id = 13, NewspaperId = 1, SeasonNumber = 1, IssueNumber = 3 });

            var issues = _issues.Where(e => e.SeasonNumber == 1).Take(2).ToList();

            GivenFailedDownload(issues);

            VerifyIssueSearch(issues);
            VerifyNoSeasonSearch();
        }

        [Test]
        public void should_search_for_each_season_if_download_contained_multiple_entire_seasons()
        {
            GivenFailedDownload(_issues);

            VerifySeasonSearch(1);
            VerifySeasonSearch(2);
            VerifySeasonSearch(3);
            VerifyNoIssueSearch();
        }

        [Test]
        public void should_search_for_issues_of_partial_seasons_in_multi_season_download()
        {
            var partialSeasonIssue = _issues.Single(e => e.SeasonNumber == 3 && e.IssueNumber == 1);
            var issues = _issues.Where(e => e.SeasonNumber < 3).Append(partialSeasonIssue).ToList();

            GivenFailedDownload(issues);

            VerifySeasonSearch(1);
            VerifySeasonSearch(2);
            VerifyIssueSearch([partialSeasonIssue]);
        }
    }
}
