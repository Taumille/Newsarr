using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V5.Newspaper
{
    public class NewspaperTranslationResource
    {
        public Language? Language { get; set; }
        public string? Title { get; set; }
        public string? Overview { get; set; }
    }

    public static class NewspaperTranslationResourceMapper
    {
        public static NewspaperTranslationResource ToResource(this NewspaperTranslation model)
        {
            return new NewspaperTranslationResource
            {
                Language = model.Language,
                Title = model.Title,
                Overview = model.Overview
            };
        }

        public static List<NewspaperTranslationResource> ToResource(this IEnumerable<NewspaperTranslation> models)
        {
            return models.Select(ToResource).ToList();
        }
    }
}
