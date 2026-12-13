using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueMonitoredServiceTests
{
    [TestFixture]
    public class LegacySetIssueMontitoredFixture : CoreTest<IssueMonitoredService>
    {
        private Newspaper _newspaper;
        private List<Issue> _issues;

        [SetUp]
        public void Setup()
        {
            var seasons = 4;

            _newspaper = Builder<Newspaper>.CreateNew()
                                     .Build();

            _issues = Builder<Issue>.CreateListOfSize(seasons)
                                        .All()
                                        .With(e => e.Monitored = true)
                                        .With(e => e.AirDateUtc = DateTime.UtcNow.AddDays(-7))

                                        // Missing
                                        .TheFirst(1)
                                        .With(e => e.IssueFileId = 0)

                                        // Has File
                                        .TheNext(1)
                                        .With(e => e.IssueFileId = 1)

                                         // Future
                                        .TheNext(1)
                                        .With(e => e.IssueFileId = 0)
                                        .With(e => e.AirDateUtc = DateTime.UtcNow.AddDays(7))

                                        // Future/TBA
                                        .TheNext(1)
                                        .With(e => e.IssueFileId = 0)
                                        .With(e => e.AirDateUtc = null)
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(It.IsAny<int>()))
                  .Returns(_issues);
        }


        [Test]
        public void should_be_able_to_monitor_newspaper_without_changing_issues()
        {
            Subject.SetIssueMonitoredStatus(_newspaper, null);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.IsAny<Newspaper>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.UpdateIssues(It.IsAny<List<Issue>>()), Times.Never());
        }

        [Test]
        public void should_be_able_to_monitor_all_issues()
        {
            Subject.SetIssueMonitoredStatus(_newspaper, new MonitoringOptions());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.UpdateIssues(It.Is<List<Issue>>(l => l.All(e => e.Monitored))));
        }

        [Test]
        public void should_be_able_to_monitor_missing_issues_only()
        {
            var monitoringOptions = new MonitoringOptions
                                    {
                                        IgnoreIssuesWithFiles = true,
                                        IgnoreIssuesWithoutFiles = false
                                    };

            Subject.SetIssueMonitoredStatus(_newspaper, monitoringOptions);

            VerifyMonitored(e => !e.HasFile);
            VerifyNotMonitored(e => e.HasFile);
        }

        [Test]
        public void should_be_able_to_monitor_new_issues_only()
        {
            var monitoringOptions = new MonitoringOptions
            {
                IgnoreIssuesWithFiles = true,
                IgnoreIssuesWithoutFiles = true
            };

            Subject.SetIssueMonitoredStatus(_newspaper, monitoringOptions);

            VerifyMonitored(e => e.AirDateUtc.HasValue && e.AirDateUtc.Value.After(DateTime.UtcNow));
            VerifyMonitored(e => !e.AirDateUtc.HasValue);
            VerifyNotMonitored(e => e.AirDateUtc.HasValue && e.AirDateUtc.Value.Before(DateTime.UtcNow));
        }






        private void VerifyMonitored(Func<Issue, bool> predicate)
        {
            Mocker.GetMock<IIssueService>()
                .Verify(v => v.UpdateIssues(It.Is<List<Issue>>(l => l.Where(predicate).All(e => e.Monitored))));
        }

        private void VerifyNotMonitored(Func<Issue, bool> predicate)
        {
            Mocker.GetMock<IIssueService>()
                .Verify(v => v.UpdateIssues(It.Is<List<Issue>>(l => l.Where(predicate).All(e => !e.Monitored))));
        }


    }
}
