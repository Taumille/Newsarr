using System.Collections.Generic;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V3.Newspaper
{
    [V3ApiController("newspaper/editor")]
    public class NewspaperEditorController : Controller
    {
        private readonly INewspaperService _newspaperService;
        private readonly NewspaperEditorValidator _newspaperEditorValidator;

        public NewspaperEditorController(INewspaperService newspaperService, NewspaperEditorValidator newspaperEditorValidator)
        {
            _newspaperService = newspaperService;
            _newspaperEditorValidator = newspaperEditorValidator;
        }

        [HttpPut]
        public object SaveAll([FromBody] NewspaperEditorResource resource)
        {
            var newspaperToUpdate = _newspaperService.GetNewspaper(resource.NewspaperIds);

            foreach (var newspaper in newspaperToUpdate)
            {
                if (resource.Monitored.HasValue)
                {
                    newspaper.Monitored = resource.Monitored.Value;
                }

                if (resource.MonitorNewItems.HasValue)
                {
                    newspaper.MonitorNewItems = resource.MonitorNewItems.Value;
                }

                if (resource.QualityProfileId.HasValue)
                {
                    newspaper.QualityProfileId = resource.QualityProfileId.Value;
                }

                if (resource.NewspaperType.HasValue)
                {
                    newspaper.NewspaperType = resource.NewspaperType.Value;
                }

                if (resource.SeasonFolder.HasValue)
                {
                    newspaper.SeasonFolder = resource.SeasonFolder.Value;
                }

                if (resource.RootFolderPath.IsNotNullOrWhiteSpace())
                {
                    newspaper.RootFolderPath = resource.RootFolderPath;
                }

                if (resource.Language != null)
                {
                    newspaper.Language = resource.Language;
                }

                if (resource.Tags != null)
                {
                    var newTags = resource.Tags;
                    var applyTags = resource.ApplyTags;

                    switch (applyTags)
                    {
                        case ApplyTags.Add:
                            newTags.ForEach(t => newspaper.Tags.Add(t));
                            break;
                        case ApplyTags.Remove:
                            newTags.ForEach(t => newspaper.Tags.Remove(t));
                            break;
                        case ApplyTags.Replace:
                            newspaper.Tags = new HashSet<int>(newTags);
                            break;
                    }
                }

                var validationResult = _newspaperEditorValidator.Validate(newspaper);

                if (!validationResult.IsValid)
                {
                    throw new ValidationException(validationResult.Errors);
                }
            }

            var updated = _newspaperService.UpdateNewspaper(newspaperToUpdate, resource.MoveFiles);

            return Accepted(updated.ToResource());
        }

        [HttpDelete]
        public object DeleteNewspaper([FromBody] NewspaperEditorResource resource)
        {
            _newspaperService.DeleteNewspaper(resource.NewspaperIds, resource.DeleteFiles, resource.AddImportListExclusion);

            return new { };
        }
    }
}
