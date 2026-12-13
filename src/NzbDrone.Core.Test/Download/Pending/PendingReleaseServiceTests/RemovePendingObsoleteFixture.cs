using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Crypto;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class RemovePendingObsoleteFixture : CoreTest<PendingReleaseService>
    {
        private List<PendingRelease> _pending;
        private Issue _issue;

        [SetUp]
        public void Setup()
        {
            _pending = new List<PendingRelease>();

            _issue = Builder<Issue>.CreateNew()
                                       .Build();

            Mocker.GetMock<IPendingReleaseRepository>()
                 .Setup(s => s.AllByNewspaperId(It.IsAny<int>()))
                 .Returns(_pending);

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.All())
                  .Returns(_pending);

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(It.IsAny<int>()))
                  .Returns(new Newspaper());

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Newspaper> { new Newspaper() });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<Newspaper>()))
                  .Returns(new RemoteIssue { Issues = new List<Issue> { _issue } });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetIssues(It.IsAny<ParsedIssueInfo>(), It.IsAny<Newspaper>(), It.IsAny<bool>(), null))
                  .Returns(new List<Issue> { _issue });
        }

        private void AddPending(int id, int seasonNumber, int[] issues)
        {
            _pending.Add(new PendingRelease
             {
                 Id = id,
                 Title = "Newspaper.Title.S01E05.abc-Newsarr",
                 ParsedIssueInfo = new ParsedIssueInfo { SeasonNumbers = [seasonNumber], IssueNumbers = issues },
                 Release = Builder<ReleaseInfo>.CreateNew().Build()
             });
        }

        private void InitializeReleases()
        {
            Subject.Handle(new ApplicationStartedEvent());
        }

        [Test]
        public void should_remove_same_release()
        {
            AddPending(id: 1, seasonNumber: 2, issues: new[] { 3 });

            var queueId = HashConverter.GetHashInt31(string.Format("pending-{0}-ep{1}", 1, _issue.Id));

            InitializeReleases();
            Subject.RemovePendingQueueItemsObsolete(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_remove_multiple_releases_release()
        {
            AddPending(id: 1, seasonNumber: 2, issues: new[] { 1 });
            AddPending(id: 2, seasonNumber: 2, issues: new[] { 2 });
            AddPending(id: 3, seasonNumber: 2, issues: new[] { 3 });
            AddPending(id: 4, seasonNumber: 2, issues: new[] { 3 });

            var queueId = HashConverter.GetHashInt31(string.Format("pending-{0}-ep{1}", 3, _issue.Id));

            InitializeReleases();
            Subject.RemovePendingQueueItemsObsolete(queueId);

            AssertRemoved(3, 4);
        }

        [Test]
        public void should_not_remove_different_season()
        {
            AddPending(id: 1, seasonNumber: 2, issues: new[] { 1 });
            AddPending(id: 2, seasonNumber: 2, issues: new[] { 1 });
            AddPending(id: 3, seasonNumber: 3, issues: new[] { 1 });
            AddPending(id: 4, seasonNumber: 3, issues: new[] { 1 });

            var queueId = HashConverter.GetHashInt31(string.Format("pending-{0}-ep{1}", 1, _issue.Id));

            InitializeReleases();
            Subject.RemovePendingQueueItemsObsolete(queueId);

            AssertRemoved(1, 2);
        }

        [Test]
        public void should_not_remove_different_issues()
        {
            AddPending(id: 1, seasonNumber: 2, issues: new[] { 1 });
            AddPending(id: 2, seasonNumber: 2, issues: new[] { 1 });
            AddPending(id: 3, seasonNumber: 2, issues: new[] { 2 });
            AddPending(id: 4, seasonNumber: 2, issues: new[] { 3 });

            var queueId = HashConverter.GetHashInt31(string.Format("pending-{0}-ep{1}", 1, _issue.Id));

            InitializeReleases();
            Subject.RemovePendingQueueItemsObsolete(queueId);

            AssertRemoved(1, 2);
        }

        [Test]
        public void should_not_remove_multiissues()
        {
            AddPending(id: 1, seasonNumber: 2, issues: new[] { 1 });
            AddPending(id: 2, seasonNumber: 2, issues: new[] { 1, 2 });

            var queueId = HashConverter.GetHashInt31(string.Format("pending-{0}-ep{1}", 1, _issue.Id));

            InitializeReleases();
            Subject.RemovePendingQueueItemsObsolete(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_not_remove_singleissues()
        {
            AddPending(id: 1, seasonNumber: 2, issues: new[] { 1 });
            AddPending(id: 2, seasonNumber: 2, issues: new[] { 1, 2 });

            var queueId = HashConverter.GetHashInt31(string.Format("pending-{0}-ep{1}", 2, _issue.Id));

            InitializeReleases();
            Subject.RemovePendingQueueItemsObsolete(queueId);

            AssertRemoved(2);
        }

        private void AssertRemoved(params int[] ids)
        {
            Mocker.GetMock<IPendingReleaseRepository>().Verify(c => c.DeleteMany(It.Is<IEnumerable<int>>(s => s.SequenceEqual(ids))));

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<PendingReleasesUpdatedEvent>()), Times.Exactly(2));
        }
    }
}
