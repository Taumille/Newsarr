using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class NewspaperSearchServiceFixture : CoreTest<NewspaperSearchService>
    {
        private Newspaper _newspaper;
        private List<Issue> _issues;

        [SetUp]
        public void Setup()
        {
            _newspaper = new Newspaper
            {
                Id = 1,
                Title = "Title"
            };

            _issues = Builder<Issue>.CreateListOfSize(3)
                .All()
                .With(e => e.NewspaperId = _newspaper.Id)
                .With(e => e.Monitored = true)
                .With(e => e.IssueFileId = 0)
                .With(e => e.AirDateUtc = DateTime.UtcNow.AddDays(-1))
                .Build()
                .ToList();

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(It.IsAny<int>()))
                  .Returns(_newspaper);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(It.IsAny<int>()))
                  .Returns(_issues);

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.IssueSearch(It.IsAny<Issue>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<IProcessDownloadDecisions>()
                  .Setup(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                  .ReturnsAsync(new ProcessedDecisions(new List<DownloadDecision>(), new List<DownloadDecision>(), new List<DownloadDecision>()));
        }

        [Test]
        public void should_search_all_monitored_issues()
        {
            Subject.Execute(new NewspaperSearchCommand { NewspaperId = _newspaper.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.IssueSearch(It.IsAny<Issue>(), true, false), Times.Exactly(_issues.Count));
        }

        [Test]
        public void should_only_search_monitored_issues()
        {
            _issues[0].Monitored = false;

            Subject.Execute(new NewspaperSearchCommand { NewspaperId = _newspaper.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.IssueSearch(It.IsAny<Issue>(), true, false), Times.Exactly(_issues.Count(e => e.Monitored)));
        }

        [Test]
        public void should_not_search_issues_that_have_a_file()
        {
            _issues[0].IssueFileId = 1;

            Subject.Execute(new NewspaperSearchCommand { NewspaperId = _newspaper.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.IssueSearch(It.IsAny<Issue>(), true, false), Times.Exactly(_issues.Count(e => !e.HasFile)));
        }

        [Test]
        public void should_not_search_issues_that_have_not_aired()
        {
            _issues[0].AirDateUtc = DateTime.UtcNow.AddDays(1);

            Subject.Execute(new NewspaperSearchCommand { NewspaperId = _newspaper.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.IssueSearch(It.IsAny<Issue>(), true, false), Times.Exactly(_issues.Count(e => e.AirDateUtc.Value.Before(DateTime.UtcNow))));
        }
    }
}
