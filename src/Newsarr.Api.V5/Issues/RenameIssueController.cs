using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using Newsarr.Http.REST;
using NzbDrone.Core.MediaFiles;

namespace Newsarr.Api.V5.Issues;

[V5ApiController("rename")]
public class RenameIssueController : Controller
{
    private readonly IRenameIssueFileService _renameIssueFileService;

    public RenameIssueController(IRenameIssueFileService renameIssueFileService)
    {
        _renameIssueFileService = renameIssueFileService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<RenameIssueResource>> GetIssues(int newspaperId, int? seasonNumber)
    {
        if (seasonNumber.HasValue)
        {
            return TypedResults.Ok(_renameIssueFileService.GetRenamePreviews(newspaperId, seasonNumber.Value).ToResource());
        }

        return TypedResults.Ok(_renameIssueFileService.GetRenamePreviews(newspaperId).ToResource());
    }

    [HttpGet("bulk")]
    [Produces("application/json")]
    public Results<Ok<List<RenameIssueResource>>, BadRequest> GetIssues([FromQuery] List<int> newspaperIds)
    {
        if (newspaperIds is { Count: 0 })
        {
            throw new BadRequestException("newspaperIds must be provided");
        }

        if (newspaperIds.Any(newspaperId => newspaperId <= 0))
        {
            throw new BadRequestException("newspaperIds must be positive integers");
        }

        return TypedResults.Ok(_renameIssueFileService.GetRenamePreviews(newspaperIds).ToResource());
    }
}
