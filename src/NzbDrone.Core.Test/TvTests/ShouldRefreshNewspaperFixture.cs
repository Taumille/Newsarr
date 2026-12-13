using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class ShouldRefreshNewspaperFixture : TestBase<ShouldRefreshNewspaper>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(v => v.Status = NewspaperStatusType.Continuing)
                                     .Build();

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(_newspaper.Id))
                  .Returns(Builder<Issue>.CreateListOfSize(2)
                                           .All()
                                           .With(e => e.AirDateUtc = DateTime.Today.AddDays(-100))
                                           .Build()
                                           .ToList());
        }

        private void GivenNewspaperIsEnded()
        {
            _newspaper.Status = NewspaperStatusType.Ended;
        }

        private void GivenNewspaperIsDeleted()
        {
            _newspaper.Status = NewspaperStatusType.Deleted;
        }

        private void GivenNewspaperIsUpcoming()
        {
            _newspaper.Status = NewspaperStatusType.Upcoming;
        }

        private void GivenNewspaperLastRefreshedMonthsAgo()
        {
            _newspaper.LastInfoSync = DateTime.UtcNow.AddDays(-90);
        }

        private void GivenNewspaperLastRefreshedYesterday()
        {
            _newspaper.LastInfoSync = DateTime.UtcNow.AddDays(-1);
        }

        private void GivenNewspaperLastRefreshedHalfADayAgo()
        {
            _newspaper.LastInfoSync = DateTime.UtcNow.AddHours(-12);
        }

        private void GivenNewspaperLastRefreshedRecently()
        {
            _newspaper.LastInfoSync = DateTime.UtcNow.AddMinutes(-30);
        }

        private void GivenRecentlyAired()
        {
            Mocker.GetMock<IIssueService>()
                              .Setup(s => s.GetIssueByNewspaper(_newspaper.Id))
                              .Returns(Builder<Issue>.CreateListOfSize(2)
                                                       .TheFirst(1)
                                                       .With(e => e.AirDateUtc = DateTime.Today.AddDays(-7))
                                                       .TheLast(1)
                                                       .With(e => e.AirDateUtc = DateTime.Today.AddDays(-100))
                                                       .Build()
                                                       .ToList());
        }

        [Test]
        public void should_return_true_if_running_newspaper_last_refreshed_more_than_6_hours_ago()
        {
            GivenNewspaperLastRefreshedHalfADayAgo();

            Subject.ShouldRefresh(_newspaper).Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_running_newspaper_last_refreshed_less_than_6_hours_ago()
        {
            GivenNewspaperLastRefreshedRecently();

            Subject.ShouldRefresh(_newspaper).Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_ended_newspaper_last_refreshed_yesterday()
        {
            GivenNewspaperIsEnded();
            GivenNewspaperLastRefreshedYesterday();

            Subject.ShouldRefresh(_newspaper).Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_newspaper_last_refreshed_more_than_30_days_ago()
        {
            GivenNewspaperIsEnded();
            GivenNewspaperLastRefreshedMonthsAgo();

            Subject.ShouldRefresh(_newspaper).Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_issue_aired_in_last_30_days()
        {
            GivenNewspaperIsEnded();
            GivenNewspaperLastRefreshedYesterday();

            GivenRecentlyAired();

            Subject.ShouldRefresh(_newspaper).Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_recently_refreshed_ended_show_has_not_aired_for_30_days()
        {
            GivenNewspaperIsEnded();
            GivenNewspaperLastRefreshedYesterday();

            Subject.ShouldRefresh(_newspaper).Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_recently_refreshed_ended_show_aired_in_last_30_days()
        {
            GivenNewspaperIsEnded();
            GivenNewspaperLastRefreshedRecently();

            GivenRecentlyAired();

            Subject.ShouldRefresh(_newspaper).Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_deleted_newspaper_last_refreshed_more_than_6_hours_ago()
        {
            GivenNewspaperLastRefreshedHalfADayAgo();
            GivenNewspaperIsDeleted();

            Subject.ShouldRefresh(_newspaper).Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_upcoming_newspaper_last_refreshed_more_than_6_hours_ago()
        {
            GivenNewspaperLastRefreshedHalfADayAgo();
            GivenNewspaperIsUpcoming();

            Subject.ShouldRefresh(_newspaper).Should().BeTrue();
        }
    }
}
