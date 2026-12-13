using System;
using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Tv
{
    public interface IPublicationScheduleService
    {
        List<Issue> GetIssues(Newspaper newspaper, DateTime from, DateTime to);
        List<Season> GetSeasons(IEnumerable<Issue> issues);
    }

    public class PublicationScheduleService : IPublicationScheduleService
    {
        // How far back and forward issues are generated around today.
        public const int HistoryDays = 365;
        public const int FutureDays = 30;

        public List<Issue> GetIssues(Newspaper newspaper, DateTime from, DateTime to)
        {
            var issues = new List<Issue>();

            for (var date = from.Date; date <= to.Date; date = date.AddDays(1))
            {
                if (!IsPublicationDay(newspaper, date))
                {
                    continue;
                }

                issues.Add(new Issue
                {
                    NewspaperId = newspaper.Id,
                    SeasonNumber = date.Year,
                    IssueNumber = date.DayOfYear,
                    Title = date.ToString(Issue.AIR_DATE_FORMAT),
                    AirDate = date.ToString(Issue.AIR_DATE_FORMAT),
                    AirDateUtc = DateTime.SpecifyKind(date, DateTimeKind.Utc),
                    Monitored = true
                });
            }

            return issues;
        }

        public List<Season> GetSeasons(IEnumerable<Issue> issues)
        {
            return issues.Select(i => i.SeasonNumber)
                         .Distinct()
                         .OrderBy(year => year)
                         .Select(year => new Season { SeasonNumber = year, Monitored = true })
                         .ToList();
        }

        private static bool IsPublicationDay(Newspaper newspaper, DateTime date)
        {
            switch (newspaper.PublicationInterval)
            {
                case PublicationIntervalType.Daily:
                case PublicationIntervalType.TwiceDaily:
                    return true;

                case PublicationIntervalType.Weekly:
                    return IsScheduledDay(newspaper, date);

                case PublicationIntervalType.Biweekly:
                    return IsScheduledDay(newspaper, date) && IsEvenWeek(date);

                case PublicationIntervalType.Monthly:
                    return date.Day == 1;

                case PublicationIntervalType.Quarterly:
                    return date.Day == 1 && (date.Month - 1) % 3 == 0;

                case PublicationIntervalType.Semiannual:
                    return date.Day == 1 && (date.Month == 1 || date.Month == 7);

                case PublicationIntervalType.Annual:
                    return date.Day == 1 && date.Month == 1;

                default:
                    return false;
            }
        }

        private static bool IsScheduledDay(Newspaper newspaper, DateTime date)
        {
            if (newspaper.PublicationDays != null && newspaper.PublicationDays.Any())
            {
                return newspaper.PublicationDays.Contains((int)date.DayOfWeek);
            }

            // Fall back to the weekday the publication first aired, then Monday.
            var anchor = newspaper.FirstAired ?? newspaper.Added;

            return date.DayOfWeek == (anchor == default ? DayOfWeek.Monday : anchor.DayOfWeek);
        }

        private static bool IsEvenWeek(DateTime date)
        {
            var weeks = (date.Date - new DateTime(2000, 1, 3)).Days / 7;

            return weeks % 2 == 0;
        }
    }
}
