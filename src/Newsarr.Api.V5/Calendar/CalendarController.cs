using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Api.V5.Issues;
using Newsarr.Http;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;

namespace Newsarr.Api.V5.Calendar
{
    [V5ApiController]
    public class CalendarController : IssueControllerWithSignalR
    {
        private readonly ITagService _tagService;

        public CalendarController(IBroadcastSignalRMessage signalR,
                            IIssueService issueService,
                            INewspaperService newspaperService,
                            IUpgradableSpecification qualityUpgradableSpecification,
                            ITagService tagService,
                            ICustomFormatCalculationService formatCalculator)
            : base(issueService, newspaperService, qualityUpgradableSpecification, formatCalculator, signalR)
        {
            _tagService = tagService;
        }

        [HttpGet]
        [Produces("application/json")]
        public Ok<List<IssueResource>> GetCalendar(DateTime? start, DateTime? end, bool includeUnmonitored = false, bool includeSpecials = true, string tags = "", [FromQuery] CalendarSubresource[]? includeSubresources = null)
        {
            var startUse = start ?? DateTime.Today;
            var endUse = end ?? DateTime.Today.AddDays(2);
            var issues = _issueService.IssuesBetweenDates(startUse, endUse, includeUnmonitored, includeSpecials);
            var newspaperById = _newspaperService.FindNewspaper(issues.Select(e => e.NewspaperId).Distinct()).ToDictionary(s => s.Id);
            var parsedTags = new List<int>();
            var result = new List<Issue>();

            if (tags.IsNotNullOrWhiteSpace())
            {
                parsedTags.AddRange(tags.Split(',').Select(_tagService.GetTag).Select(t => t.Id));
            }

            foreach (var issue in issues)
            {
                if (!newspaperById.TryGetValue(issue.NewspaperId, out var newspaper))
                {
                    continue;
                }

                if (parsedTags.Any() && parsedTags.None(newspaper.Tags.Contains))
                {
                    continue;
                }

                issue.Newspaper = newspaper;

                result.Add(issue);
            }

            var includeNewspaper = includeSubresources.Contains(CalendarSubresource.Newspaper);
            var includeIssueFile = includeSubresources.Contains(CalendarSubresource.IssueFile);
            var includeIssueImages = includeSubresources.Contains(CalendarSubresource.Images);

            var resources = MapToResource(result, includeNewspaper, includeIssueFile, includeIssueImages);

            return TypedResults.Ok(resources.OrderBy(e => e.AirDateUtc).ToList());
        }
    }
}
