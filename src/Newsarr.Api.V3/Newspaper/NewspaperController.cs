using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using Newsarr.Http.Extensions;
using Newsarr.Http.REST;
using Newsarr.Http.REST.Attributes;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.NewspaperStats;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.SignalR;

namespace Newsarr.Api.V3.Newspaper
{
    [V3ApiController]
    public class NewspaperController : RestControllerWithSignalR<NewspaperResource, NzbDrone.Core.Tv.Newspaper>,
                                IHandle<IssueImportedEvent>,
                                IHandle<IssueFileDeletedEvent>,
                                IHandle<NewspaperUpdatedEvent>,
                                IHandle<NewspaperEditedEvent>,
                                IHandle<NewspaperDeletedEvent>,
                                IHandle<NewspaperRenamedEvent>,
                                IHandle<NewspaperBulkEditedEvent>,
                                IHandle<MediaCoversUpdatedEvent>
    {
        private readonly INewspaperService _newspaperService;
        private readonly INewspaperTranslationService _newspaperTranslationService;
        private readonly IAddNewspaperService _addNewspaperService;
        private readonly INewspaperStatisticsService _newspaperStatisticsService;
        private readonly ISceneMappingService _sceneMappingService;
        private readonly IMapCoversToLocal _coverMapper;
        private readonly IRootFolderService _rootFolderService;

        public NewspaperController(IBroadcastSignalRMessage signalRBroadcaster,
                            INewspaperService newspaperService,
                            INewspaperTranslationService newspaperTranslationService,
                            IAddNewspaperService addNewspaperService,
                            INewspaperStatisticsService newspaperStatisticsService,
                            ISceneMappingService sceneMappingService,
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
                            NewspaperFolderAsRootFolderValidator newspaperFolderAsRootFolderValidator)
            : base(signalRBroadcaster)
        {
            _newspaperService = newspaperService;
            _newspaperTranslationService = newspaperTranslationService;
            _addNewspaperService = addNewspaperService;
            _newspaperStatisticsService = newspaperStatisticsService;
            _sceneMappingService = sceneMappingService;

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

            PostValidator.RuleFor(s => s.Title).NotEmpty();
            PostValidator.RuleFor(s => s.TvdbId).GreaterThan(0).SetValidator(newspaperExistsValidator);
        }

        [HttpGet]
        [Produces("application/json")]
        public List<NewspaperResource> AllNewspaper(int? tvdbId, bool includeSeasonImages = false)
        {
            var newspaperStats = _newspaperStatisticsService.NewspaperStatistics();
            var newspaperResources = new List<NewspaperResource>();
            var translations = new List<NewspaperTranslation>();

            if (tvdbId.HasValue)
            {
                newspaperResources.AddIfNotNull(_newspaperService.FindByTvdbId(tvdbId.Value).ToResource(includeSeasonImages));
            }
            else
            {
                newspaperResources.AddRange(_newspaperService.GetAllNewspaper().Select(s => s.ToResource(includeSeasonImages)));
            }

            if (newspaperResources.Count == 1)
            {
                translations.AddRange(_newspaperTranslationService.GetTranslations(newspaperResources.First().Id));
            }
            else if (newspaperResources.Count > 1)
            {
                translations.AddRange(_newspaperTranslationService.GetTranslations());
            }

            MapCoversToLocal(newspaperResources.ToArray());
            LinkNewspaperStatistics(newspaperResources, newspaperStats.ToDictionary(x => x.NewspaperId));
            PopulateAlternateTitles(newspaperResources);
            PopulateTranslations(newspaperResources, translations.GroupBy(x => x.NewspaperId).ToDictionary(x => x.Key, g => g.ToList()));
            newspaperResources.ForEach(LinkRootFolderPath);

            return newspaperResources;
        }

        [NonAction]
        public override Results<Ok<NewspaperResource>, NotFound> GetResourceByIdWithErrorHandler(int id)
        {
            return base.GetResourceByIdWithErrorHandler(id);
        }

        [RestGetById]
        [Produces("application/json")]
        public ActionResult<NewspaperResource> GetResourceByIdWithErrorHandler(int id, [FromQuery] bool includeSeasonImages = false)
        {
            try
            {
                return GetNewspaperResourceById(id, includeSeasonImages);
            }
            catch (ModelNotFoundException)
            {
                return NotFound();
            }
        }

        protected override NewspaperResource GetResourceById(int id)
        {
            var includeSeasonImages = Request?.GetBooleanQueryParameter("includeSeasonImages", false) ?? false;

            // Parse IncludeImages and use it
            return GetNewspaperResourceById(id, includeSeasonImages);
        }

        private NewspaperResource GetNewspaperResourceById(int id, bool includeSeasonImages = false)
        {
            var newspaper = _newspaperService.GetNewspaper(id);

            // Parse IncludeImages and use it
            return GetNewspaperResource(newspaper, includeSeasonImages);
        }

        [RestPostById]
        [Consumes("application/json")]
        [Produces("application/json")]
        public ActionResult<NewspaperResource> AddNewspaper([FromBody] NewspaperResource newspaperResource)
        {
            var newspaper = _addNewspaperService.AddNewspaper(newspaperResource.ToModel());

            return Created(newspaper.Id);
        }

        [RestPutById]
        [Consumes("application/json")]
        [Produces("application/json")]
        public ActionResult<NewspaperResource> UpdateNewspaper([FromBody] NewspaperResource newspaperResource, [FromQuery] bool moveFiles = false)
        {
            var newspaper = _newspaperService.GetNewspaper(newspaperResource.Id);
            var sourcePath = newspaper.Path;
            var destinationPath = newspaperResource.Path;
            var seasonType = newspaper.SeasonType;
            var language = newspaper.Language;

            var model = newspaperResource.ToModel(newspaper);

            // Don't change the season type for an existing newspaper
            model.SeasonType = seasonType;
            model.Language = newspaperResource.Language ?? language;

            _newspaperService.UpdateNewspaper(model, sourcePath, destinationPath, moveFiles);

            return Accepted(newspaperResource.Id);
        }

        [RestDeleteById]
        public void DeleteNewspaper(int id, bool deleteFiles = false, bool addImportListExclusion = false)
        {
            _newspaperService.DeleteNewspaper(new List<int> { id }, deleteFiles, addImportListExclusion);
        }

        private NewspaperResource GetNewspaperResource(NzbDrone.Core.Tv.Newspaper newspaper, bool includeSeasonImages)
        {
            if (newspaper == null)
            {
                return null;
            }

            var resource = newspaper.ToResource(includeSeasonImages);
            MapCoversToLocal(resource);
            FetchAndLinkNewspaperStatistics(resource);
            PopulateAlternateTitles(resource);
            FetchAndPopulateTranslations(resource);
            LinkRootFolderPath(resource);

            return resource;
        }

        private void MapCoversToLocal(params IEnumerable<NewspaperResource> newspaper)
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
                    season.Statistics = newspaperStatistics.SeasonStatistics.SingleOrDefault(s => s.SeasonNumber == season.SeasonNumber).ToResource();
                }
            }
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

        private void FetchAndPopulateTranslations(NewspaperResource resource)
        {
            var translations = _newspaperTranslationService.GetTranslations(resource.Id);

            PopulateTranslations(resource, translations);
        }

        private void PopulateTranslations(List<NewspaperResource> resources, Dictionary<int, List<NewspaperTranslation>> translations)
        {
            foreach (var resource in resources)
            {
                if (translations.TryGetValue(resource.Id, out var newspaperTranslations))
                {
                    PopulateTranslations(resource, newspaperTranslations);
                }
            }
        }

        private void PopulateTranslations(NewspaperResource resource, List<NewspaperTranslation> translations)
        {
            resource.Translations = translations.ToResource();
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
            resource.IssuesChanged = message.IssuesChanged;
            BroadcastResourceChange(ModelAction.Updated, resource);
        }

        [NonAction]
        public void Handle(NewspaperDeletedEvent message)
        {
            foreach (var newspaper in message.Newspaper)
            {
                BroadcastResourceChange(ModelAction.Deleted, GetNewspaperResource(newspaper, false));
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
                BroadcastResourceChange(ModelAction.Updated, GetNewspaperResource(newspaper, false));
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
    }
}
