using NzbDrone.Core.Tv;

namespace Newsarr.Api.V5.Newspaper
{
    public class SeasonTypeResource
    {
        public string? Name { get; set; }
        public string? Type { get; set; }
        public List<int> SeasonNumbers { get; set; } = [];
        public int IssueCount { get; set; }
    }

    public static class SeasonTypeResourceMapper
    {
        public static SeasonTypeResource ToResource(this SeasonType model)
        {
            return new SeasonTypeResource
            {
                Name = model.Name,
                Type = model.Type,
                SeasonNumbers = model.SeasonNumbers,
                IssueCount = model.IssueCount
            };
        }

        public static List<SeasonTypeResource> ToResource(this IEnumerable<SeasonType> models)
        {
            return models.Select(ToResource).ToList();
        }
    }
}
