using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Api.V3.Issues;
using Newsarr.Http;
using Newsarr.Http.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;

namespace Newsarr.Api.V3.Wanted
{
    [V3ApiController("wanted/cutoff")]
    public class CutoffController : IssueControllerWithSignalR
    {
        private readonly IIssueCutoffService _issueCutoffService;

        public CutoffController(IIssueCutoffService issueCutoffService,
                            IIssueService issueService,
                            INewspaperService newspaperService,
                            IUpgradableSpecification upgradableSpecification,
                            ICustomFormatCalculationService formatCalculator,
                            IBroadcastSignalRMessage signalRBroadcaster)
            : base(issueService, newspaperService, upgradableSpecification, formatCalculator, signalRBroadcaster)
        {
            _issueCutoffService = issueCutoffService;
        }

        [HttpGet]
        [Produces("application/json")]
        public PagingResource<IssueResource> GetCutoffUnmetIssues([FromQuery] PagingRequestResource paging, bool includeNewspaper = false, bool includeIssueFile = false, bool includeImages = false, bool monitored = true)
        {
            var pagingResource = new PagingResource<IssueResource>(paging);
            var pagingSpec = pagingResource.MapToPagingSpec<IssueResource, Issue>(
                new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "issues.airDateUtc",
                    "issues.lastSearchTime",
                    "newspaper.sortTitle"
                },
                "issues.airDateUtc",
                SortDirection.Ascending);

            if (monitored)
            {
                pagingSpec.FilterExpressions.Add(v => v.Monitored == true && v.Newspaper.Monitored == true);
            }
            else
            {
                pagingSpec.FilterExpressions.Add(v => v.Monitored == false || v.Newspaper.Monitored == false);
            }

            var resource = pagingSpec.ApplyToPage(spec => _issueCutoffService.IssuesWhereCutoffUnmet(spec), v => MapToResource(v, includeNewspaper, includeIssueFile, includeImages));

            return resource;
        }
    }
}
