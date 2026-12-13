using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Api.V5.CustomFormats;
using Newsarr.Api.V5.Issues;
using Newsarr.Api.V5.Newspaper;
using Newsarr.Http;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.Parser;

namespace Newsarr.Api.V5.Parse;

[V5ApiController]
public class ParseController : Controller
{
    private readonly IParsingService _parsingService;
    private readonly IRemoteIssueAggregationService _aggregationService;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public ParseController(IParsingService parsingService,
                           IRemoteIssueAggregationService aggregationService,
                           ICustomFormatCalculationService formatCalculator)
    {
        _parsingService = parsingService;
        _aggregationService = aggregationService;
        _formatCalculator = formatCalculator;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<ParseResource> Parse(string? title, string? path)
    {
        if (title.IsNullOrWhiteSpace())
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title
            });
        }

        var parsedIssueInfo = path.IsNotNullOrWhiteSpace() ? Parser.ParsePath(path) : Parser.ParseTitle(title);

        // Try to parse a season title if previous parsing failed and we're not dealing with a path.
        if (parsedIssueInfo == null && path.IsNullOrWhiteSpace())
        {
            parsedIssueInfo = Parser.ParseSeasonTitle(title);
        }

        if (parsedIssueInfo == null)
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title
            });
        }

        var remoteIssue = _parsingService.Map(parsedIssueInfo, 0, 0, null, 0);

        if (remoteIssue != null)
        {
            _aggregationService.Augment(remoteIssue);

            remoteIssue.CustomFormats = _formatCalculator.ParseCustomFormat(remoteIssue, 0);
            remoteIssue.CustomFormatScore = remoteIssue.Newspaper?.QualityProfile?.Value.CalculateCustomFormatScore(remoteIssue.CustomFormats) ?? 0;

            return TypedResults.Ok(new ParseResource
            {
                Title = title,
                ParsedIssueInfo = remoteIssue.ParsedIssueInfo,
                Newspaper = remoteIssue.Newspaper?.ToResource(),
                Issues = remoteIssue.Issues.ToResource(),
                Languages = remoteIssue.Languages,
                CustomFormats = remoteIssue.CustomFormats?.ToResource(false),
                CustomFormatScore = remoteIssue.CustomFormatScore
            });
        }
        else
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title,
                ParsedIssueInfo = parsedIssueInfo
            });
        }
    }
}
