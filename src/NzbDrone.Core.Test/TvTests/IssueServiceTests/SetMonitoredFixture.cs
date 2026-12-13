using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Test.TvTests.IssueServiceTests
{
    [TestFixture]
    public class SetMonitoredFixture : CoreTest<IssueService>
    {
        [Test]
        public void should_publish_event_with_distinct_newspaper_ids_when_setting_multiple_issues()
        {
            var issues = Builder<Issue>.CreateListOfSize(3)
                .TheFirst(2).With(e => e.NewspaperId = 1)
                .TheLast(1).With(e => e.NewspaperId = 2)
                .Build()
                .ToList();

            var ids = issues.Select(e => e.Id).ToList();

            Mocker.GetMock<IIssueRepository>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(issues);

            Subject.SetMonitored(ids, false);

            Mocker.GetMock<IIssueRepository>()
                  .Verify(v => v.SetMonitored(It.Is<IEnumerable<int>>(i => i.SequenceEqual(ids)), false), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<NewspaperIssuesMonitoredChangedEvent>(e => e.NewspaperIds.OrderBy(i => i).SequenceEqual(new[] { 1, 2 }))), Times.Once());
        }

        [Test]
        public void should_publish_event_with_newspaper_id_when_setting_single_issue()
        {
            var issue = Builder<Issue>.CreateNew()
                .With(e => e.Id = 10)
                .With(e => e.NewspaperId = 5)
                .Build();

            Mocker.GetMock<IIssueRepository>()
                  .Setup(s => s.Get(10))
                  .Returns(issue);

            Subject.SetIssueMonitored(10, true);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<NewspaperIssuesMonitoredChangedEvent>(e => e.NewspaperIds.SequenceEqual(new[] { 5 }))), Times.Once());
        }
    }
}
