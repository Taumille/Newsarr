using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V3.Newspaper
{
    public class NewspaperTranslationResource
    {
        public Language Language { get; set; }
        public string Title { get; set; }
        public string Overview { get; set; }
    }

    public static class NewspaperTranslationResourceMapper
    {
        public static NewspaperTranslationResource ToResource(this NewspaperTranslation model)
        {
            if (model == null)
            {
                return null;
            }

            return new NewspaperTranslationResource
            {
                Language = model.Language,
                Title = model.Title,
                Overview = model.Overview
            };
        }

        public static NewspaperTranslation ToModel(this NewspaperTranslationResource resource)
        {
            if (resource == null)
            {
                return null;
            }

            return new NewspaperTranslation
            {
                Language = resource.Language,
                Title = resource.Title,
                Overview = resource.Overview
            };
        }

        public static List<NewspaperTranslationResource> ToResource(this IEnumerable<NewspaperTranslation> models)
        {
            return models.Select(ToResource).ToList();
        }

        public static List<NewspaperTranslation> ToModel(this IEnumerable<NewspaperTranslationResource> resources)
        {
            return resources.Select(ToModel).ToList();
        }
    }
}
