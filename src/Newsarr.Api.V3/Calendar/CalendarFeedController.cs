using System;
using System.Collections.Generic;
using System.Linq;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V3.Calendar
{
    [V3FeedController("calendar")]
    public class CalendarFeedController : Controller
    {
        private readonly IIssueService _issueService;
        private readonly INewspaperService _newspaperService;
        private readonly ITagService _tagService;

        public CalendarFeedController(IIssueService issueService, INewspaperService newspaperService, ITagService tagService)
        {
            _issueService = issueService;
            _newspaperService = newspaperService;
            _tagService = tagService;
        }

        [HttpGet("Newsarr.ics")]
        public IActionResult GetCalendarFeed(int pastDays = 7, int futureDays = 28, string tags = "", bool unmonitored = false, bool premieresOnly = false, bool asAllDay = false)
        {
            var start = DateTime.Today.AddDays(-pastDays);
            var end = DateTime.Today.AddDays(futureDays);
            var parsedTags = new List<int>();

            if (tags.IsNotNullOrWhiteSpace())
            {
                parsedTags.AddRange(tags.Split(',').Select(_tagService.GetTag).Select(t => t.Id));
            }

            var issues = _issueService.IssuesBetweenDates(start, end, unmonitored, true);
            var newspaperById = _newspaperService.FindNewspaper(issues.Select(e => e.NewspaperId).Distinct()).ToDictionary(s => s.Id);
            var calendar = new Ical.Net.Calendar
            {
                ProductId = "-//sonarr.tv//Newsarr//EN"
            };

            var calendarName = "Newsarr TV Schedule";
            calendar.AddProperty(new CalendarProperty("NAME", calendarName));
            calendar.AddProperty(new CalendarProperty("X-WR-CALNAME", calendarName));

            foreach (var issue in issues.OrderBy(v => v.AirDateUtc.Value))
            {
                if (!newspaperById.TryGetValue(issue.NewspaperId, out var newspaper))
                {
                    continue;
                }

                if (premieresOnly && (issue.SeasonNumber == 0 || issue.IssueNumber != 1))
                {
                    continue;
                }

                if (parsedTags.Any() && parsedTags.None(newspaper.Tags.Contains))
                {
                    continue;
                }

                var occurrence = calendar.Create<CalendarEvent>();
                occurrence.Uid = "NzbDrone_issue_" + issue.Id;
                occurrence.Status = issue.HasFile ? EventStatus.Confirmed : EventStatus.Tentative;
                occurrence.Description = issue.Overview;
                occurrence.Categories = new List<string>() { newspaper.Network };

                if (asAllDay)
                {
                    occurrence.Start = new CalDateTime(issue.AirDateUtc.Value, false);
                }
                else
                {
                    occurrence.Start = new CalDateTime(issue.AirDateUtc.Value, true);
                    occurrence.End = new CalDateTime(issue.AirDateUtc.Value.AddMinutes(newspaper.Runtime), true);
                }

                switch (newspaper.NewspaperType)
                {
                    case NewspaperTypes.Daily:
                        occurrence.Summary = $"{newspaper.Title} - {issue.Title}";
                        break;
                    default:
                        occurrence.Summary = $"{newspaper.Title} - {issue.SeasonNumber}x{issue.IssueNumber:00} - {issue.Title}";
                        break;
                }
            }

            var serializer = new SerializerFactory().Build(calendar.GetType(), new SerializationContext()) as IStringSerializer;
            var icalendar = serializer?.SerializeToString(calendar);

            return icalendar is null ? NoContent() : Content(icalendar, "text/calendar");
        }
    }
}
