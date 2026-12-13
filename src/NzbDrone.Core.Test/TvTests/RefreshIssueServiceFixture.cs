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
                issues.Add(new Issue
                {
                    Id = i + 1,
                    NewspaperId = newspaper.Id,
                    SeasonNumber = (i / 10) + 1,
                    IssueNumber = (i % 10) + 1,
                    Title = $"Issue {i + 1}",
                    AirDate = DateTime.UtcNow.AddDays(i - 5).ToString("yyyy-MM-dd"),
                    AirDateUtc = DateTime.UtcNow.AddDays(i - 5)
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

            return newspaper;
        }

        private Newspaper GetAnimeNewspaper()
        {
            var newspaper = Builder<Newspaper>.CreateNew().Build();
            newspaper.NewspaperType = NewspaperTypes.Anime;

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
        public void should_delete_duplicated_issues_based_on_season_issue_number()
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
            var newspaper = GetNewspaper();
            newspaper.Seasons = new List<Season>();
            newspaper.Seasons.Add(new Season { SeasonNumber = 1, Monitored = false });

            var issues = GetIssues();

            issues.ForEach(e => e.Monitored = true);

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(issues);

            Subject.RefreshIssueInfo(newspaper, GetIssues());

            _updatedIssues.Should().HaveSameCount(GetIssues());
            _updatedIssues.Should().OnlyContain(e => e.Monitored == true);
        }

        [Test]
        public void should_not_set_monitored_status_for_old_issues_to_false_if_issues_existed()
        {
            var newspaper = GetNewspaper();
            newspaper.Seasons = new List<Season>();
            newspaper.Seasons.Add(new Season { SeasonNumber = 1, Monitored = true });

            var issues = GetIssues().OrderBy(v => v.SeasonNumber).ThenBy(v => v.IssueNumber).Take(5).ToList();

            issues[1].AirDateUtc = DateTime.UtcNow.AddDays(-15);
            issues[2].AirDateUtc = DateTime.UtcNow.AddDays(-10);
            issues[3].AirDateUtc = DateTime.UtcNow.AddDays(1);

            var existingIssues = issues.Skip(4).ToList();

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(existingIssues);

            Subject.RefreshIssueInfo(newspaper, issues);

            _insertedIssues = _insertedIssues.OrderBy(v => v.IssueNumber).ToList();

            _insertedIssues.Should().HaveCount(4);
            _insertedIssues[0].Monitored.Should().Be(true);
            _insertedIssues[1].Monitored.Should().Be(true);
            _insertedIssues[2].Monitored.Should().Be(true);
            _insertedIssues[3].Monitored.Should().Be(true);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_remove_duplicate_remote_issues_before_processing()
        {
            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue>());

            var issues = Builder<Issue>.CreateListOfSize(5)
                                           .TheFirst(2)
                                           .With(e => e.SeasonNumber = 1)
                                           .With(e => e.IssueNumber = 1)
                                           .Build()
                                           .ToList();

            Subject.RefreshIssueInfo(GetNewspaper(), issues);

            _insertedIssues.Should().HaveCount(issues.Count - 1);
            _updatedIssues.Should().BeEmpty();
            _deletedIssues.Should().BeEmpty();
        }

        [Test]
        public void should_set_absolute_issue_number_for_anime()
        {
            var issues = Builder<Issue>.CreateListOfSize(3).Build().ToList();

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue>());

            Subject.RefreshIssueInfo(GetAnimeNewspaper(), issues);

            _insertedIssues.All(e => e.AbsoluteIssueNumber.HasValue).Should().BeTrue();
            _updatedIssues.Should().BeEmpty();
            _deletedIssues.Should().BeEmpty();
        }

        [Test]
        public void should_set_absolute_issue_number_even_if_not_previously_set_for_anime()
        {
            var issues = Builder<Issue>.CreateListOfSize(3).Build().ToList();

            var existingIssues = issues.JsonClone();
            existingIssues.ForEach(e => e.AbsoluteIssueNumber = null);

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(existingIssues);

            Subject.RefreshIssueInfo(GetAnimeNewspaper(), issues);

            _insertedIssues.Should().BeEmpty();
            _updatedIssues.All(e => e.AbsoluteIssueNumber.HasValue).Should().BeTrue();
            _deletedIssues.Should().BeEmpty();
        }

        [Test]
        public void should_ignore_issues_with_no_absolute_issue_in_distinct_by_absolute()
        {
            var issues = Builder<Issue>.CreateListOfSize(10)
                                           .Build()
                                           .ToList();

            issues[0].AbsoluteIssueNumber = null;
            issues[1].AbsoluteIssueNumber = null;
            issues[2].AbsoluteIssueNumber = null;
            issues[3].AbsoluteIssueNumber = null;
            issues[4].AbsoluteIssueNumber = null;

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue>());

            Subject.RefreshIssueInfo(GetAnimeNewspaper(), issues);

            _insertedIssues.Should().HaveCount(issues.Count);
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
                                           .With(e => e.SeasonNumber = 1)
                                           .With(e => e.AirDate = now.ToShortDateString())
                                           .With(e => e.AirDateUtc = now)
                                           .Build()
                                           .ToList();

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
                                           .With(e => e.SeasonNumber = 1)
                                           .With(e => e.AirDate = now.ToShortDateString())
                                           .With(e => e.AirDateUtc = now)
                                           .Build()
                                           .ToList();

            Subject.RefreshIssueInfo(newspaper, issues);

            _insertedIssues.Should().OnlyContain(e => e.AirDateUtc.Value.ToString("s") == issues.First().AirDateUtc.Value.ToString("s"));
        }

        [Test]
        public void should_match_anime_issues_by_season_and_issue_numbers()
        {
            var issues = Builder<Issue>.CreateListOfSize(2)
                .Build()
                .ToList();

            issues[0].AbsoluteIssueNumber = null;
            issues[0].SeasonNumber.Should().NotBe(issues[1].SeasonNumber);
            issues[0].IssueNumber.Should().NotBe(issues[1].IssueNumber);

            var existingIssue = new Issue
            {
                SeasonNumber = issues[0].SeasonNumber,
                IssueNumber = issues[0].IssueNumber,
                AbsoluteIssueNumber = issues[1].AbsoluteIssueNumber
            };

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue> { existingIssue });

            Subject.RefreshIssueInfo(GetAnimeNewspaper(), issues);

            _updatedIssues.First().SeasonNumber.Should().Be(issues[0].SeasonNumber);
            _updatedIssues.First().IssueNumber.Should().Be(issues[0].IssueNumber);
            _updatedIssues.First().AbsoluteIssueNumber.Should().Be(issues[0].AbsoluteIssueNumber);

            _insertedIssues.First().SeasonNumber.Should().Be(issues[1].SeasonNumber);
            _insertedIssues.First().IssueNumber.Should().Be(issues[1].IssueNumber);
            _insertedIssues.First().AbsoluteIssueNumber.Should().Be(issues[1].AbsoluteIssueNumber);
        }

        [Test]
        public void should_mark_updated_issues_that_have_newly_added_absolute_issue_number()
        {
            var issues = Builder<Issue>.CreateListOfSize(3)
                .Build()
                .ToList();

            var existingIssues = new List<Issue>
            {
                issues[0],
                issues[1]
            };

            existingIssues[0].AbsoluteIssueNumber = null;

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(existingIssues);

            Subject.RefreshIssueInfo(GetAnimeNewspaper(), issues);

            _updatedIssues.First().SeasonNumber.Should().Be(issues[1].SeasonNumber);
            _updatedIssues.First().IssueNumber.Should().Be(issues[1].IssueNumber);
            _updatedIssues.First().AbsoluteIssueNumber.Should().NotBeNull();
            _updatedIssues.First().AbsoluteIssueNumberAdded.Should().BeTrue();

            _insertedIssues.Any(e => e.AbsoluteIssueNumberAdded).Should().BeFalse();
        }

        [Test]
        public void should_monitor_new_issue_if_season_is_monitored()
        {
            var newspaper = GetNewspaper();
            newspaper.Seasons = new List<Season>();
            newspaper.Seasons.Add(new Season { SeasonNumber = 1, Monitored = true });

            var issues = Builder<Issue>.CreateListOfSize(2)
                .All()
                .With(e => e.SeasonNumber = 1)
                .Build()
                .ToList();

            var existingIssue = new Issue
            {
                SeasonNumber = issues[0].SeasonNumber,
                IssueNumber = issues[0].IssueNumber,
                Monitored = true
            };

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue> { existingIssue });

            Subject.RefreshIssueInfo(newspaper, issues);

            _updatedIssues.Should().HaveCount(1);
            _insertedIssues.Should().HaveCount(1);
            _insertedIssues.Should().OnlyContain(e => e.Monitored == true);
        }

        [Test]
        public void should_not_monitor_new_issue_if_season_is_not_monitored()
        {
            var newspaper = GetNewspaper();
            newspaper.Seasons = new List<Season>();
            newspaper.Seasons.Add(new Season { SeasonNumber = 1, Monitored = false });

            var issues = Builder<Issue>.CreateListOfSize(2)
                .All()
                .With(e => e.SeasonNumber = 1)
                .Build()
                .ToList();

            var existingIssue = new Issue
            {
                SeasonNumber = issues[0].SeasonNumber,
                IssueNumber = issues[0].IssueNumber,
                Monitored = true
            };

            Mocker.GetMock<IIssueService>().Setup(c => c.GetIssueByNewspaper(It.IsAny<int>()))
                .Returns(new List<Issue> { existingIssue });

            Subject.RefreshIssueInfo(newspaper, issues);

            _updatedIssues.Should().HaveCount(1);
            _insertedIssues.Should().HaveCount(1);
            _insertedIssues.Should().OnlyContain(e => e.Monitored == false);
        }
    }
}
