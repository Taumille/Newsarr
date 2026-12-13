using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class RefreshIssueServiceFixture : CoreTest<RefreshIssueService>
    {
        private List<Issue> _insertedIssues;
        private List<Issue> _updatedIssues;
        private List<Issue> _deletedIssues;
        private Tuple<Newspaper, List<Issue>> _gameOfThrones;

        [OneTimeSetUp]
        public void TestFixture()
        {
            var newspaper = new Newspaper
            {
                Id = 1,
                TvdbId = 121361,
                Title = "Game of Thrones",
                CleanTitle = "gameofthrones",
                SortTitle = "game of thrones",
                Status = NewspaperStatusType.Continuing,
                Runtime = 60,
                Year = 2011,
                FirstAired = new DateTime(2011, 4, 17, 0, 0, 0, DateTimeKind.Utc)
            };

            var issues = new List<Issue>();

            for (var i = 0; i < 20; i++)
            {
                var airDate = DateTime.UtcNow.AddDays(i - 5);

                issues.Add(new Issue
                {
                    Id = i + 1,
                    NewspaperId = newspaper.Id,
                    IssueNumber = (i % 10) + 1,
                    Title = $"Issue {i + 1}",
                    AirDate = airDate.ToString("yyyy-MM-dd"),
                    AirDateUtc = airDate
                });
            }

            _gameOfThrones = new Tuple<Newspaper, List<Issue>>(newspaper, issues);
        }

        private List<Issue> GetIssues()
        {
            return _gameOfThrones.Item2.JsonClone();
        }

        private Newspaper GetNewspaper()
        {
            var newspaper = _gameOfThrones.Item1.JsonClone();
            newspaper.MonitorNewItems = NewItemMonitorTypes.All;

            return newspaper;
        }

        private Newspaper GetAnimeNewspaper()
        {
            var newspaper = Builder<Newspaper>.CreateNew().Build();
            newspaper.NewspaperType = NewspaperTypes.Anime;
            newspaper.MonitorNewItems = NewItemMonitorTypes.All;

            return newspaper;
        }

        [SetUp]
        public void Setup()
        {
            _insertedIssues = new List<Issue>();
            _updatedIssues = new List<Issue>();
            _deletedIssues = new List<Issue>();

            Mocker.GetMock<IIssueService>().Setup(c => c.InsertMany(It.IsAny<List<Issue>>()))
                .Callback<List<Issue>>(e => _insertedIssues = e);

            Mocker.GetMock<IIssueService>().Setup(c => c.UpdateMany(It.IsAny<List<Issue>>()))
                .Callback<List<Issue>>(e => _updatedIssues = e);

            Mocker.GetMock<IIssueService>().Setup(c => c.DeleteMany(It.IsAny<List<Issue>>()))
                .Callback<List<Issue>>(e => _deletedIssues = e);
        }

        [Test]
        public void should_create_all_when_no_existing_issues()
        {
            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue>());

            Subject.RefreshIssueInfo(GetNewspaper(), GetIssues());

            _insertedIssues.Should().HaveSameCount(GetIssues());
            _updatedIssues.Should().BeEmpty();
            _deletedIssues.Should().BeEmpty();
        }

        [Test]
        public void should_update_all_when_all_existing_issues()
        {
            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(GetIssues());

            Subject.RefreshIssueInfo(GetNewspaper(), GetIssues());

            _insertedIssues.Should().BeEmpty();
            _updatedIssues.Should().HaveSameCount(GetIssues());
            _deletedIssues.Should().BeEmpty();
        }

        [Test]
        public void should_delete_all_when_all_existing_issues_are_gone_from_datasource()
        {
            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(GetIssues());

            Subject.RefreshIssueInfo(GetNewspaper(), new List<Issue>());

            _insertedIssues.Should().BeEmpty();
            _updatedIssues.Should().BeEmpty();
            _deletedIssues.Should().HaveSameCount(GetIssues());
        }

        [Test]
        public void should_delete_duplicated_issues_based_on_air_date()
        {
            var duplicateIssues = GetIssues().Skip(5).Take(2).ToList();

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(GetIssues().Union(duplicateIssues).ToList());

            Subject.RefreshIssueInfo(GetNewspaper(), GetIssues());

            _insertedIssues.Should().BeEmpty();
            _updatedIssues.Should().HaveSameCount(GetIssues());
            _deletedIssues.Should().HaveSameCount(duplicateIssues);
        }

        [Test]
        public void should_not_change_monitored_status_for_existing_issues()
        {
            var issues = GetIssues();

            issues.ForEach(e => e.Monitored = true);

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(issues);

            Subject.RefreshIssueInfo(GetNewspaper(), GetIssues());

            _updatedIssues.Should().HaveSameCount(GetIssues());
            _updatedIssues.Should().OnlyContain(e => e.Monitored == true);
        }

        [Test]
        public void should_not_set_monitored_status_for_old_issues_to_false_if_issues_existed()
        {
            var issues = GetIssues().OrderBy(v => v.AirDateUtc).ThenBy(v => v.IssueNumber).Take(5).ToList();

            issues[1].AirDateUtc = DateTime.UtcNow.AddDays(-15);
            issues[2].AirDateUtc = DateTime.UtcNow.AddDays(-10);
            issues[3].AirDateUtc = DateTime.UtcNow.AddDays(1);

            var existingIssues = issues.Skip(4).ToList();

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(existingIssues);

            Subject.RefreshIssueInfo(GetNewspaper(), issues);

            _insertedIssues.Should().HaveCount(4);
            _insertedIssues.Should().OnlyContain(e => e.Monitored == true);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_remove_duplicate_remote_issues_before_processing()
        {
            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue>());

            var airDate = DateTime.UtcNow;

            var issues = Builder<Issue>.CreateListOfSize(5)
                                           .All()
                                           .With(e => e.IssueNumber = 1)
                                           .With(e => e.AirDate = airDate.ToString("yyyy-MM-dd"))
                                           .With(e => e.AirDateUtc = airDate)
                                           .Build()
                                           .ToList();

            Subject.RefreshIssueInfo(GetNewspaper(), issues);

            _insertedIssues.Should().HaveCount(1);
            _updatedIssues.Should().BeEmpty();
            _deletedIssues.Should().BeEmpty();
        }

        [Test]
        public void should_override_empty_airdate_for_direct_to_dvd()
        {
            var newspaper = GetNewspaper();
            newspaper.Status = NewspaperStatusType.Ended;

            var issues = Builder<Issue>.CreateListOfSize(10)
                                           .All()
                                           .With(v => v.AirDateUtc = null)
                                           .BuildListOfNew();

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue>());

            List<Issue> updateIssues = null;
            Mocker.GetMock<IIssueService>().Setup(c => c.InsertMany(It.IsAny<List<Issue>>()))
                .Callback<List<Issue>>(c => updateIssues = c);

            Subject.RefreshIssueInfo(newspaper, issues);

            updateIssues.Should().NotBeNull();
            updateIssues.Should().NotBeEmpty();
            updateIssues.All(v => v.AirDateUtc.HasValue).Should().BeTrue();
        }

        [Test]
        public void should_use_tba_for_issue_title_when_null()
        {
            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue>());

            var issues = Builder<Issue>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.Title = null)
                                           .Build()
                                           .ToList();

            Subject.RefreshIssueInfo(GetNewspaper(), issues);

            _insertedIssues.First().Title.Should().Be("TBA");
        }

        [Test]
        public void should_update_air_date_when_multiple_issues_air_on_the_same_day()
        {
            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue>());

            var now = DateTime.UtcNow;
            var newspaper = GetNewspaper();

            var issues = Builder<Issue>.CreateListOfSize(2)
                                           .All()
                                           .With(e => e.AirDate = now.ToShortDateString())
                                           .With(e => e.AirDateUtc = now)
                                           .Build()
                                           .ToList();

            issues[0].IssueNumber = 1;
            issues[1].IssueNumber = 2;

            Subject.RefreshIssueInfo(newspaper, issues);

            _insertedIssues.First().AirDateUtc.Value.ToString("s").Should().Be(issues.First().AirDateUtc.Value.ToString("s"));
            _insertedIssues.Last().AirDateUtc.Value.ToString("s").Should().Be(issues.First().AirDateUtc.Value.AddMinutes(newspaper.Runtime).ToString("s"));
        }

        [Test]
        public void should_not_update_air_date_when_more_than_three_issues_air_on_the_same_day()
        {
            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue>());

            var now = DateTime.UtcNow;
            var newspaper = GetNewspaper();

            var issues = Builder<Issue>.CreateListOfSize(4)
                                           .All()
                                           .With(e => e.AirDate = now.ToShortDateString())
                                           .With(e => e.AirDateUtc = now)
                                           .Build()
                                           .ToList();

            Subject.RefreshIssueInfo(newspaper, issues);

            _insertedIssues.Should().OnlyContain(e => e.AirDateUtc.Value.ToString("s") == issues.First().AirDateUtc.Value.ToString("s"));
        }

        [Test]
        public void should_mark_updated_issues_that_have_newly_added_absolute_issue_number()
        {
            var issues = Builder<Issue>.CreateListOfSize(3)
                .All()
                .With(e => e.AirDateUtc = DateTime.UtcNow)
                .Build()
                .ToList();

            for (var i = 0; i < issues.Count; i++)
            {
                issues[i].AirDateUtc = DateTime.UtcNow.AddDays(i);
                issues[i].AirDate = issues[i].AirDateUtc.Value.ToString("yyyy-MM-dd");
            }

            var existingIssues = new List<Issue> { issues[0], issues[1] };

            existingIssues[0].AbsoluteIssueNumber = null;

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(existingIssues);

            Subject.RefreshIssueInfo(GetAnimeNewspaper(), issues);

            _updatedIssues.Should().Contain(e => e.AbsoluteIssueNumberAdded);
            _insertedIssues.Any(e => e.AbsoluteIssueNumberAdded).Should().BeFalse();
        }

        [Test]
        public void should_monitor_new_issue_when_monitor_new_items_is_all()
        {
            var newspaper = GetNewspaper();
            newspaper.MonitorNewItems = NewItemMonitorTypes.All;

            var issues = GetIssues().Take(2).ToList();

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue> { GetIssues().First() });

            Subject.RefreshIssueInfo(newspaper, issues);

            _insertedIssues.Should().HaveCount(1);
            _insertedIssues.Should().OnlyContain(e => e.Monitored == true);
        }

        [Test]
        public void should_not_monitor_new_issue_when_monitor_new_items_is_none()
        {
            var newspaper = GetNewspaper();
            newspaper.MonitorNewItems = NewItemMonitorTypes.None;

            var issues = GetIssues().Take(2).ToList();

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue> { GetIssues().First() });

            Subject.RefreshIssueInfo(newspaper, issues);

            _insertedIssues.Should().HaveCount(1);
            _insertedIssues.Should().OnlyContain(e => e.Monitored == false);
        }
    }
}
