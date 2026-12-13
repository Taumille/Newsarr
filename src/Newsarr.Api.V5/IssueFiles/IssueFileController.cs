using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using Newsarr.Http.REST;
using Newsarr.Http.REST.Attributes;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;
using BadRequestException = Newsarr.Http.REST.BadRequestException;

namespace Newsarr.Api.V5.IssueFiles;

[V5ApiController]
public class IssueFileController : RestControllerWithSignalR<IssueFileResource, IssueFile>,
                             IHandle<IssueFileAddedEvent>,
                             IHandle<IssueFileDeletedEvent>
{
    private readonly IMediaFileService _mediaFileService;
    private readonly IDeleteMediaFiles _mediaFileDeletionService;
    private readonly INewspaperService _newspaperService;
    private readonly ICustomFormatCalculationService _formatCalculator;
    private readonly IUpgradableSpecification _upgradableSpecification;

    public IssueFileController(IBroadcastSignalRMessage signalRBroadcaster,
                         IMediaFileService mediaFileService,
                         IDeleteMediaFiles mediaFileDeletionService,
                         INewspaperService newspaperService,
                         ICustomFormatCalculationService formatCalculator,
                         IUpgradableSpecification upgradableSpecification)
        : base(signalRBroadcaster)
    {
        _mediaFileService = mediaFileService;
        _mediaFileDeletionService = mediaFileDeletionService;
        _newspaperService = newspaperService;
        _formatCalculator = formatCalculator;
        _upgradableSpecification = upgradableSpecification;
    }

    protected override IssueFileResource GetResourceById(int id)
    {
        var issueFile = _mediaFileService.Get(id);
        var newspaper = _newspaperService.GetNewspaper(issueFile.NewspaperId);

        var resource = issueFile.ToResource(newspaper, _upgradableSpecification, _formatCalculator);

        return resource;
    }

    [HttpGet]
    [Produces("application/json")]
    public Results<Ok<List<IssueFileResource>>, BadRequest> GetIssueFiles(int? newspaperId, [FromQuery] List<int>? issueFileIds)
    {
        if (!newspaperId.HasValue && issueFileIds?.Any() == false)
        {
            throw new BadRequestException("newspaperId or issueFileIds must be provided");
        }

        if (newspaperId.HasValue)
        {
            var newspaper = _newspaperService.GetNewspaper(newspaperId.Value);
            var files = _mediaFileService.GetFilesByNewspaper(newspaperId.Value);

            if (files == null)
            {
                return TypedResults.Ok(new List<IssueFileResource>());
            }

            return TypedResults.Ok(files.ConvertAll(e => e.ToResource(newspaper, _upgradableSpecification, _formatCalculator)));
        }
        else
        {
            var issueFiles = _mediaFileService.Get(issueFileIds);

            return TypedResults.Ok(issueFiles.GroupBy(e => e.NewspaperId)
                               .SelectMany(f => f.ToList()
                                                 .ConvertAll(e => e.ToResource(_newspaperService.GetNewspaper(f.Key), _upgradableSpecification, _formatCalculator)))
                               .ToList());
        }
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<IssueFileResource>, NotFound> SetQuality([FromBody] IssueFileResource issueFileResource)
    {
        var issueFile = _mediaFileService.Get(issueFileResource.Id);
        issueFile.Quality = issueFileResource.Quality;

        if (issueFileResource.SceneName != null && SceneChecker.IsSceneTitle(issueFileResource.SceneName))
        {
            issueFile.SceneName = issueFileResource.SceneName;
        }

        if (issueFileResource.ReleaseGroup != null)
        {
            issueFile.ReleaseGroup = issueFileResource.ReleaseGroup;
        }

        _mediaFileService.Update(issueFile);
        return TypedAccepted(issueFile.Id);
    }

    [RestDeleteById]
    public Results<NoContent, NotFound> DeleteIssueFile(int id)
    {
        var issueFile = _mediaFileService.Get(id);

        if (issueFile == null)
        {
            throw new NzbDroneClientException(HttpStatusCode.NotFound, "Issue file not found");
        }

        var newspaper = _newspaperService.GetNewspaper(issueFile.NewspaperId);

        _mediaFileDeletionService.DeleteIssueFile(newspaper, issueFile);

        return TypedResults.NoContent();
    }

    [HttpDelete("bulk")]
    [Consumes("application/json")]
    public NoContent DeleteIssueFiles([FromBody] IssueFileListResource resource)
    {
        var issueFiles = _mediaFileService.GetFiles(resource.IssueFileIds);
        var newspaper = _newspaperService.GetNewspaper(issueFiles.First().NewspaperId);

        foreach (var issueFile in issueFiles)
        {
            _mediaFileDeletionService.DeleteIssueFile(newspaper, issueFile);
        }

        return TypedResults.NoContent();
    }

    [HttpPut("bulk")]
    [Consumes("application/json")]
    public Ok<List<IssueFileResource>> SetPropertiesBulk([FromBody] List<IssueFileResource> resources)
    {
        var issueFiles = _mediaFileService.GetFiles(resources.Select(r => r.Id));

        foreach (var issueFile in issueFiles)
        {
            var resourceIssueFile = resources.Single(r => r.Id == issueFile.Id);

            if (resourceIssueFile.Languages != null)
            {
                // Don't allow user to set files with 'Original' language
                issueFile.Languages = resourceIssueFile.Languages.Where(l => l != null && l != Language.Original).ToList();
            }

            if (resourceIssueFile.Quality != null)
            {
                issueFile.Quality = resourceIssueFile.Quality;
            }

            if (resourceIssueFile.SceneName != null && SceneChecker.IsSceneTitle(resourceIssueFile.SceneName))
            {
                issueFile.SceneName = resourceIssueFile.SceneName;
            }

            if (resourceIssueFile.ReleaseGroup != null)
            {
                issueFile.ReleaseGroup = resourceIssueFile.ReleaseGroup;
            }

            if (resourceIssueFile.IndexerFlags.HasValue)
            {
                issueFile.IndexerFlags = (IndexerFlags)resourceIssueFile.IndexerFlags;
            }

            if (resourceIssueFile.ReleaseType != null)
            {
                issueFile.ReleaseType = (ReleaseType)resourceIssueFile.ReleaseType;
            }
        }

        _mediaFileService.Update(issueFiles);

        var newspaper = _newspaperService.GetNewspaper(issueFiles.First().NewspaperId);

        return TypedResults.Ok(issueFiles.ConvertAll(f => f.ToResource(newspaper, _upgradableSpecification, _formatCalculator)));
    }

    [NonAction]
    public void Handle(IssueFileAddedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.IssueFile.Id);
    }

    [NonAction]
    public void Handle(IssueFileDeletedEvent message)
    {
        BroadcastResourceChange(ModelAction.Deleted, message.IssueFile.Id);
    }
}
