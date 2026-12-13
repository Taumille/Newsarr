using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using Newsarr.Http.REST;
using Newsarr.Http.REST.Attributes;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.TPL;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.NewspaperStats;
using NzbDrone.Core.Parser;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.SignalR;

namespace Newsarr.Api.V5.Newspaper;

[V5ApiController]
public class NewspaperController : RestControllerWithSignalR<NewspaperResource, NzbDrone.Core.Tv.Newspaper>,
                            IHandle<IssueImportedEvent>,
                            IHandle<IssueFileDeletedEvent>,
                            IHandle<NewspaperUpdatedEvent>,
                            IHandle<NewspaperEditedEvent>,
                            IHandle<NewspaperDeletedEvent>,
                            IHandle<NewspaperRenamedEvent>,
                            IHandle<NewspaperBulkEditedEvent>,
                            IHandle<MediaCoversUpdatedEvent>,
                            IHandle<NewspaperIssuesMonitoredChangedEvent>
{
    private readonly INewspaperService _newspaperService;
    private readonly IAddNewspaperService _addNewspaperService;
    private readonly INewspaperStatisticsService _newspaperStatisticsService;
    private readonly ISceneMappingService _sceneMappingService;
    private readonly INewspaperTranslationService _newspaperTranslationService;
    private readonly IMapCoversToLocal _coverMapper;
    private readonly IRootFolderService _rootFolderService;

    private readonly LockByIdPool _newspaperLockPool = new();

    public NewspaperController(IBroadcastSignalRMessage signalRBroadcaster,
                        INewspaperService newspaperService,
                        IAddNewspaperService addNewspaperService,
                        INewspaperStatisticsService newspaperStatisticsService,
                        ISceneMappingService sceneMappingService,
                        INewspaperTranslationService newspaperTranslationService,
                        IMapCoversToLocal coverMapper,
                        IRootFolderService rootFolderService,
                        RootFolderValidator rootFolderValidator,
                        MappedNetworkDriveValidator mappedNetworkDriveValidator,
                        NewspaperPathValidator newspaperPathValidator,
                        NewspaperExistsValidator newspaperExistsValidator,
                        NewspaperAncestorValidator newspaperAncestorValidator,
                        SystemFolderValidator systemFolderValidator,
                        QualityProfileExistsValidator qualityProfileExistsValidator,
                        RootFolderExistsValidator rootFolderExistsValidator,
                        NewspaperFolderAsRootFolderValidator newspaperFolderAsRootFolderValidator,
                        NewspaperSeasonTypeValidator newspaperSeasonTypeValidator)
        : base(signalRBroadcaster)
    {
        _newspaperService = newspaperService;
        _addNewspaperService = addNewspaperService;
        _newspaperStatisticsService = newspaperStatisticsService;
        _sceneMappingService = sceneMappingService;
        _newspaperTranslationService = newspaperTranslationService;

        _coverMapper = coverMapper;
        _rootFolderService = rootFolderService;

        SharedValidator.RuleFor(s => s.Path).Cascade(CascadeMode.Stop)
            .IsValidPath()
            .SetValidator(rootFolderValidator)
            .SetValidator(mappedNetworkDriveValidator)
            .SetValidator(newspaperPathValidator)
            .SetValidator(newspaperAncestorValidator)
            .SetValidator(systemFolderValidator)
            .When(s => s.Path.IsNotNullOrWhiteSpace());

        PostValidator.RuleFor(s => s.Path).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .IsValidPath()
            .When(s => s.RootFolderPath.IsNullOrWhiteSpace());
        PostValidator.RuleFor(s => s.RootFolderPath).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .IsValidPath()
            .SetValidator(rootFolderExistsValidator)
            .SetValidator(newspaperFolderAsRootFolderValidator)
            .When(s => s.Path.IsNullOrWhiteSpace());

        PutValidator.RuleFor(s => s.Path).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .IsValidPath();

        SharedValidator.RuleFor(s => s.QualityProfileId).Cascade(CascadeMode.Stop)
            .ValidId()
            .SetValidator(qualityProfileExistsValidator);

        SharedValidator.RuleFor(s => s.Language).Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(l => IsoLanguages.Get(l!) != null)
            .WithMessage("Invalid Language value");

        SharedValidator.RuleFor(s => s.SeasonType).NotEmpty();
        PutValidator.RuleFor(s => s.SeasonType).SetValidator(newspaperSeasonTypeValidator);

        PostValidator.RuleFor(s => s.Title).NotEmpty();
        PostValidator.RuleFor(s => s.TvdbId).GreaterThan(0).SetValidator(newspaperExistsValidator);
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<NewspaperResource>> AllNewspaper(int? tvdbId, [FromQuery] NewspaperSubresource[]? includeSubresources = null)
    {
        var newspaperStats = _newspaperStatisticsService.NewspaperStatistics();
        var newspaperResources = new List<NewspaperResource>();
        var includeSeasonImages = includeSubresources.Contains(NewspaperSubresource.SeasonImages);

        if (tvdbId.HasValue)
        {
            newspaperResources.AddIfNotNull(_newspaperService.FindByTvdbId(tvdbId.Value)?.ToResource(includeSeasonImages));
        }
        else
        {
            newspaperResources.AddRange(_newspaperService.GetAllNewspaper().Select(s => s.ToResource(includeSeasonImages)));
        }

        MapCoversToLocal(newspaperResources.ToArray());
        LinkNewspaperStatistics(newspaperResources, newspaperStats.ToDictionary(x => x.NewspaperId));
        PopulateAlternateTitles(newspaperResources);
        PopulateTranslations(newspaperResources);
        newspaperResources.ForEach(LinkRootFolderPath);

        return TypedResults.Ok(newspaperResources);
    }

    [NonAction]
    public override Results<Ok<NewspaperResource>, NotFound> GetResourceByIdWithErrorHandler(int id)
    {
        return base.GetResourceByIdWithErrorHandler(id);
    }

    [RestGetById]
    [Produces("application/json")]
    public Results<Ok<NewspaperResource>, NotFound> GetResourceByIdWithErrorHandler(int id, [FromQuery] NewspaperSubresource[]? includeSubresources = null)
    {
        var includeSeasonImages = includeSubresources.Contains(NewspaperSubresource.SeasonImages);

        try
        {
            var newspaper = GetNewspaperResourceById(id, includeSeasonImages);

            return newspaper == null ? TypedResults.NotFound() : TypedResults.Ok(newspaper);
        }
        catch (ModelNotFoundException)
        {
            return TypedResults.NotFound();
        }
    }

    protected override NewspaperResource? GetResourceById(int id)
    {
        var includeSubresources = Request?.Query["includeSubresources"].Select(v =>
        {
            if (Enum.TryParse<NewspaperSubresource>(v, true, out var enumValue))
            {
                return enumValue;
            }

            throw new BadRequestException($"The value '{v}' is not valid.");
        }) ?? [];

        var includeSeasonImages = includeSubresources.Contains(NewspaperSubresource.SeasonImages);

        return GetNewspaperResourceById(id, includeSeasonImages);
    }

    private NewspaperResource? GetNewspaperResourceById(int id, bool includeSeasonImages)
    {
        var newspaper = _newspaperService.GetNewspaper(id);

        return GetNewspaperResource(newspaper, includeSeasonImages);
    }

    [RestPostById]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Created<NewspaperResource>, NotFound> AddNewspaper([FromBody] NewspaperResource newspaperResource)
    {
        var newspaper = _addNewspaperService.AddNewspaper(newspaperResource.ToModel());

        return TypedCreated(newspaper.Id);
    }

    [RestPutById]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Accepted<NewspaperResource>, NotFound> UpdateNewspaper([FromBody] NewspaperResource newspaperResource, [FromQuery] bool moveFiles = false)
    {
        var newspaper = _newspaperService.GetNewspaper(newspaperResource.Id);
        var sourcePath = newspaper.Path;
        var destinationPath = newspaperResource.Path;

        var model = newspaperResource.ToModel(newspaper);

        _newspaperService.UpdateNewspaper(model, sourcePath, destinationPath, moveFiles);

        return TypedAccepted(newspaperResource.Id);
    }

    [HttpPut("{id:int}/season")]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Ok<SeasonResource>, NotFound> UpdateSeasonMonitored([FromRoute] int id, [FromBody] SeasonResource seasonResource)
    {
        lock (_newspaperLockPool.GetLock(id))
        {
            var newspaper = _newspaperService.GetNewspaper(id);
            var season = newspaper.Seasons.FirstOrDefault(s => s.SeasonNumber == seasonResource.SeasonNumber);

            if (season == null)
            {
                return TypedResults.NotFound();
            }

            season.Monitored = seasonResource.Monitored;

            _newspaperService.UpdateNewspaper(newspaper);

            BroadcastResourceChange(ModelAction.Updated, GetNewspaperResource(newspaper, false)!);

            return TypedResults.Ok(season.ToResource());
        }
    }

    [RestDeleteById]
    public NoContent DeleteNewspaper(int id, bool deleteFiles = false, bool addImportListExclusion = false)
    {
        _newspaperService.DeleteNewspaper(new List<int> { id }, deleteFiles, addImportListExclusion);

        return TypedResults.NoContent();
    }

    private NewspaperResource? GetNewspaperResource(NzbDrone.Core.Tv.Newspaper? newspaper, bool includeSeasonImages)
    {
        if (newspaper == null)
        {
            return null;
        }

        var resource = newspaper.ToResource(includeSeasonImages);
        MapCoversToLocal(resource);
        FetchAndLinkNewspaperStatistics(resource);
        PopulateAlternateTitles(resource);
        PopulateTranslations(resource);
        LinkRootFolderPath(resource);

        return resource;
    }

    private void MapCoversToLocal(params NewspaperResource[] newspaper)
    {
        foreach (var newspaperResource in newspaper)
        {
            _coverMapper.ConvertToLocalUrls(newspaperResource.Id, newspaperResource.Images, newspaperResource.Added);
        }
    }

    private void FetchAndLinkNewspaperStatistics(NewspaperResource resource)
    {
        LinkNewspaperStatistics(resource, _newspaperStatisticsService.NewspaperStatistics(resource.Id, resource.QualityProfileId));
    }

    private void LinkNewspaperStatistics(List<NewspaperResource> resources, Dictionary<int, NewspaperStatistics> newspaperStatistics)
    {
        foreach (var newspaper in resources)
        {
            if (newspaperStatistics.TryGetValue(newspaper.Id, out var stats))
            {
                LinkNewspaperStatistics(newspaper, stats);
            }
        }
    }

    private void LinkNewspaperStatistics(NewspaperResource resource, NewspaperStatistics newspaperStatistics)
    {
        // Only set last aired from statistics if it's missing from the newspaper itself
        resource.LastAired ??= newspaperStatistics.LastAired;

        resource.PreviousAiring = newspaperStatistics.PreviousAiring;
        resource.NextAiring = newspaperStatistics.NextAiring;
        resource.Statistics = newspaperStatistics.ToResource(resource.Seasons);

        if (newspaperStatistics.SeasonStatistics != null)
        {
            foreach (var season in resource.Seasons)
            {
                season.Statistics = newspaperStatistics.SeasonStatistics?.SingleOrDefault(s => s.SeasonNumber == season.SeasonNumber)?.ToResource();
            }
        }
    }

    private void PopulateTranslations(List<NewspaperResource> resources)
    {
        var translations = _newspaperTranslationService.GetTranslations()
            .GroupBy(t => t.NewspaperId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var resource in resources)
        {
            if (translations.TryGetValue(resource.Id, out var newspaperTranslations))
            {
                resource.Translations = newspaperTranslations
                    .Select(t => new NewspaperTranslationResource
                    {
                        Language = t.Language,
                        Title = t.Title
                    })
                    .ToList();
            }
        }
    }

    private void PopulateTranslations(NewspaperResource resource)
    {
        resource.Translations = _newspaperTranslationService.GetTranslations(resource.Id).ToResource();
    }

    private void PopulateAlternateTitles(List<NewspaperResource> resources)
    {
        foreach (var resource in resources)
        {
            PopulateAlternateTitles(resource);
        }
    }

    private void PopulateAlternateTitles(NewspaperResource resource)
    {
        var mappings = _sceneMappingService.FindByTvdbId(resource.TvdbId);

        if (mappings == null)
        {
            return;
        }

        resource.AlternateTitles = mappings.ConvertAll(AlternateTitleResourceMapper.ToResource);
    }

    private void LinkRootFolderPath(NewspaperResource resource)
    {
        resource.RootFolderPath = _rootFolderService.GetBestRootFolderPath(resource.Path);
    }

    [NonAction]
    public void Handle(IssueImportedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.ImportedIssue.NewspaperId);
    }

    [NonAction]
    public void Handle(IssueFileDeletedEvent message)
    {
        if (message.Reason == DeleteMediaFileReason.Upgrade)
        {
            return;
        }

        BroadcastResourceChange(ModelAction.Updated, message.IssueFile.NewspaperId);
    }

    [NonAction]
    public void Handle(NewspaperUpdatedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.Newspaper.Id);
    }

    [NonAction]
    public void Handle(NewspaperEditedEvent message)
    {
        var resource = GetNewspaperResource(message.Newspaper, false);

        if (resource == null)
        {
            return;
        }

        resource.IssuesChanged = message.IssuesChanged;
        BroadcastResourceChange(ModelAction.Updated, resource);
    }

    [NonAction]
    public void Handle(NewspaperDeletedEvent message)
    {
        foreach (var newspaper in message.Newspaper)
        {
            var resource = GetNewspaperResource(newspaper, false);

            if (resource == null)
            {
                continue;
            }

            BroadcastResourceChange(ModelAction.Deleted, resource);
        }
    }

    [NonAction]
    public void Handle(NewspaperRenamedEvent message)
    {
        BroadcastResourceChange(ModelAction.Updated, message.Newspaper.Id);
    }

    [NonAction]
    public void Handle(NewspaperBulkEditedEvent message)
    {
        foreach (var newspaper in message.Newspaper)
        {
            var resource = GetNewspaperResource(newspaper, false);

            if (resource == null)
            {
                continue;
            }

            BroadcastResourceChange(ModelAction.Updated, resource);
        }
    }

    [NonAction]
    public void Handle(MediaCoversUpdatedEvent message)
    {
        if (message.Updated)
        {
            BroadcastResourceChange(ModelAction.Updated, message.Newspaper.Id);
        }
    }

    [NonAction]
    public void Handle(NewspaperIssuesMonitoredChangedEvent message)
    {
        foreach (var newspaperId in message.NewspaperIds)
        {
            BroadcastResourceChange(ModelAction.Updated, newspaperId);
        }
    }
}
