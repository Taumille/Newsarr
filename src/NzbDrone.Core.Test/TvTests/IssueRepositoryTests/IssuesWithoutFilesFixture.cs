using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueRepositoryTests
{
    [TestFixture]
    public class IssuesWithoutFilesFixture : DbTest<IssueRepository, Issue>
    {
        private Newspaper _monitoredNewspaper;
        private Newspaper _unmonitoredNewspaper;
        private PagingSpec<Issue> _pagingSpec;

        [SetUp]
        public void Setup()
        {
            _monitoredNewspaper = Builder<Newspaper>.CreateNew()
                                        .With(s => s.Id = 0)
                                        .With(s => s.TvRageId = RandomNumber)
                                        .With(s => s.Runtime = 30)
                                        .With(s => s.Monitored = true)
                                        .With(s => s.Tags = new HashSet<int> { 10, 20 })
                                        .With(s => s.TitleSlug = "Title3")
                                        .Build();

            _unmonitoredNewspaper = Builder<Newspaper>.CreateNew()
                                        .With(s => s.Id = 0)
                                        .With(s => s.TvdbId = RandomNumber)
                                        .With(s => s.Runtime = 30)
                                        .With(s => s.Monitored = false)
                                        .With(s => s.Tags = new HashSet<int> { 30 })
                                        .With(s => s.TitleSlug = "Title2")
                                        .Build();

            _monitoredNewspaper.Id = Db.Insert(_monitoredNewspaper).Id;
            _unmonitoredNewspaper.Id = Db.Insert(_unmonitoredNewspaper).Id;

            _pagingSpec = new PagingSpec<Issue>
                              {
                                  Page = 1,
                                  PageSize = 10,
                                  SortKey = "AirDate",
                                  SortDirection = SortDirection.Ascending
                              };

            var monitoredNewspaperIssues = Builder<Issue>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.NewspaperId = _monitoredNewspaper.Id)
                                           .With(e => e.IssueFileId = 0)
                                           .With(e => e.AirDateUtc = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .TheLast(1)
                                           .With(e => e.SeasonNumber = 0)
                                           .Build();

            var unmonitoredNewspaperIssues = Builder<Issue>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.NewspaperId = _unmonitoredNewspaper.Id)
                                           .With(e => e.IssueFileId = 0)
                                           .With(e => e.AirDateUtc = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .TheLast(1)
                                           .With(e => e.SeasonNumber = 0)
                                           .Build();

            var unairedIssues           = Builder<Issue>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.NewspaperId = _monitoredNewspaper.Id)
                                           .With(e => e.IssueFileId = 0)
                                           .With(e => e.AirDateUtc = DateTime.Now.AddDays(5))
                                           .With(e => e.Monitored = true)
                                           .Build();

            Db.InsertMany(monitoredNewspaperIssues);
            Db.InsertMany(unmonitoredNewspaperIssues);
            Db.InsertMany(unairedIssues);
        }

        private void GivenMonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == true && e.Newspaper.Monitored == true);
        }

        private void GivenUnmonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == false || e.Newspaper.Monitored == false);
        }

        [Test]
        public void should_get_monitored_issues()
        {
            GivenMonitoredFilterExpression();

            var issues = Subject.IssuesWithoutFiles(_pagingSpec, false);

            issues.Records.Should().HaveCount(1);
        }

        [Test]
        [Ignore("Specials not implemented")]
        public void should_get_issue_including_specials()
        {
            var issues = Subject.IssuesWithoutFiles(_pagingSpec, true);

            issues.Records.Should().HaveCount(2);
        }

        [Test]
        public void should_not_include_unmonitored_issues()
        {
            GivenMonitoredFilterExpression();

            var issues = Subject.IssuesWithoutFiles(_pagingSpec, false);

            issues.Records.Should().NotContain(e => e.Monitored == false);
        }

        [Test]
        public void should_not_contain_unmonitored_newspaper()
        {
            GivenMonitoredFilterExpression();

            var issues = Subject.IssuesWithoutFiles(_pagingSpec, false);

            issues.Records.Should().NotContain(e => e.NewspaperId == _unmonitoredNewspaper.Id);
        }

        [Test]
        public void should_not_return_unaired()
        {
            var issues = Subject.IssuesWithoutFiles(_pagingSpec, false);

            issues.TotalRecords.Should().Be(4);
        }

        [Test]
        public void should_not_return_issues_on_air()
        {
            var onAirIssue = Builder<Issue>.CreateNew()
                                               .With(e => e.Id = 0)
                                               .With(e => e.NewspaperId = _monitoredNewspaper.Id)
                                               .With(e => e.IssueFileId = 0)
                                               .With(e => e.AirDateUtc = DateTime.Now.AddMinutes(-15))
                                               .With(e => e.Monitored = true)
                                               .Build();

            Db.Insert(onAirIssue);

            var issues = Subject.IssuesWithoutFiles(_pagingSpec, false);

            issues.TotalRecords.Should().Be(4);
            issues.Records.Where(e => e.Id == onAirIssue.Id).Should().BeEmpty();
        }

        [Test]
        public void should_filter_by_newspaper_tags_when_provided()
        {
            GivenMonitoredFilterExpression();

            var issues = Subject.IssuesWithoutFiles(_pagingSpec, false, new HashSet<int> { 10 });

            issues.Records.Should().NotBeEmpty();
            issues.Records.Should().OnlyContain(e => e.NewspaperId == _monitoredNewspaper.Id);
        }

        [Test]
        public void should_filter_by_newspaper_tags_with_unmonitored_newspaper()
        {
            GivenUnmonitoredFilterExpression();

            var issues = Subject.IssuesWithoutFiles(_pagingSpec, false, new HashSet<int> { 30 });

            issues.Records.Should().OnlyContain(e => e.NewspaperId == _unmonitoredNewspaper.Id);
        }

        [Test]
        public void should_match_no_newspaper_when_tag_id_unknown()
        {
            GivenMonitoredFilterExpression();

            var issues = Subject.IssuesWithoutFiles(_pagingSpec, false, new HashSet<int> { 9999 });

            issues.Records.Should().BeEmpty();
        }

        [Test]
        public void should_ignore_empty_tag_list()
        {
            GivenMonitoredFilterExpression();

            var withFilter = Subject.IssuesWithoutFiles(_pagingSpec, false, new HashSet<int>());
            var withNull = Subject.IssuesWithoutFiles(_pagingSpec, false, null);

            withFilter.TotalRecords.Should().Be(withNull.TotalRecords);
        }
    }
}
