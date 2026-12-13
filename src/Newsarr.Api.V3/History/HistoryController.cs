using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Api.V3.Issues;
using Newsarr.Api.V3.Newspaper;
using Newsarr.Http;
using Newsarr.Http.Extensions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V3.History
{
    [V3ApiController]
    public class HistoryController : Controller
    {
        private readonly IHistoryService _historyService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IUpgradableSpecification _upgradableSpecification;
        private readonly IFailedDownloadService _failedDownloadService;
        private readonly INewspaperService _newspaperService;

        public HistoryController(IHistoryService historyService,
                             ICustomFormatCalculationService formatCalculator,
                             IUpgradableSpecification upgradableSpecification,
                             IFailedDownloadService failedDownloadService,
                             INewspaperService newspaperService)
        {
            _historyService = historyService;
            _formatCalculator = formatCalculator;
            _upgradableSpecification = upgradableSpecification;
            _failedDownloadService = failedDownloadService;
            _newspaperService = newspaperService;
        }

        protected HistoryResource MapToResource(IssueHistory model, bool includeNewspaper, bool includeIssue)
        {
            var resource = model.ToResource(_formatCalculator);

            if (includeNewspaper)
            {
                resource.Newspaper = model.Newspaper.ToResource();
            }

            if (includeIssue)
            {
                resource.Issue = model.Issue.ToResource();
            }

            if (model.Newspaper != null)
            {
                resource.QualityCutoffNotMet = _upgradableSpecification.QualityCutoffNotMet(model.Newspaper.QualityProfile.Value, model.Quality);
            }

            return resource;
        }

        [HttpGet]
        [Produces("application/json")]
        public PagingResource<HistoryResource> GetHistory([FromQuery] PagingRequestResource paging, bool includeNewspaper, bool includeIssue, [FromQuery(Name = "eventType")] int[] eventTypes, int? issueId, string downloadId, [FromQuery] int[] newspaperIds = null, [FromQuery] int[] languages = null, [FromQuery] int[] quality = null)
        {
            var pagingResource = new PagingResource<HistoryResource>(paging);
            var pagingSpec = pagingResource.MapToPagingSpec<HistoryResource, IssueHistory>(
                new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "date",
                    "newspaper.sortTitle"
                },
                "date",
                SortDirection.Descending);

            if (eventTypes != null && eventTypes.Any())
            {
                pagingSpec.FilterExpressions.Add(v => eventTypes.Contains((int)v.EventType));
            }

            if (issueId.HasValue)
            {
                pagingSpec.FilterExpressions.Add(h => h.IssueId == issueId);
            }

            if (downloadId.IsNotNullOrWhiteSpace())
            {
                pagingSpec.FilterExpressions.Add(h => h.DownloadId == downloadId);
            }

            if (newspaperIds != null && newspaperIds.Any())
            {
                pagingSpec.FilterExpressions.Add(h => newspaperIds.Contains(h.NewspaperId));
            }

            return pagingSpec.ApplyToPage(h => _historyService.Paged(pagingSpec, languages, quality), h => MapToResource(h, includeNewspaper, includeIssue));
        }

        [HttpGet("since")]
        [Produces("application/json")]
        public List<HistoryResource> GetHistorySince(DateTime date, IssueHistoryEventType? eventType = null, bool includeNewspaper = false, bool includeIssue = false)
        {
            return _historyService.Since(date, eventType).Select(h => MapToResource(h, includeNewspaper, includeIssue)).ToList();
        }

        [HttpGet("newspaper")]
        [Produces("application/json")]
        public List<HistoryResource> GetNewspaperHistory(int newspaperId, int? seasonNumber, IssueHistoryEventType? eventType = null, bool includeNewspaper = false, bool includeIssue = false)
        {
            var newspaper = _newspaperService.GetNewspaper(newspaperId);

            if (seasonNumber.HasValue)
            {
                return _historyService.GetBySeason(newspaperId, seasonNumber.Value, eventType).Select(h =>
                {
                    h.Newspaper = newspaper;

                    return MapToResource(h, includeNewspaper, includeIssue);
                }).ToList();
            }

            return _historyService.GetByNewspaper(newspaperId, eventType).Select(h =>
            {
                h.Newspaper = newspaper;

                return MapToResource(h, includeNewspaper, includeIssue);
            }).ToList();
        }

        [HttpPost("failed/{id}")]
        public object MarkAsFailed([FromRoute] int id)
        {
            _failedDownloadService.MarkAsFailed(id);
            return new { };
        }
    }
}
