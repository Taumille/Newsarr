using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookNewspaper
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string TitleSlug { get; set; }
        public string Path { get; set; }
        public int TvdbId { get; set; }
        public int TvMazeId { get; set; }
        public int TmdbId { get; set; }
        public string ImdbId { get; set; }
        public HashSet<int> MalIds { get; set; }
        public HashSet<int> AniListIds { get; set; }
        public NewspaperTypes Type { get; set; }
        public int Year { get; set; }
        public List<string> Genres { get; set; }
        public List<WebhookImage> Images { get; set; }
        public List<string> Tags { get; set; }
        public Language OriginalLanguage { get; set; }
        public string OriginalCountry { get; set; }

        public WebhookNewspaper()
        {
        }

        public WebhookNewspaper(Newspaper newspaper, List<string> tags)
        {
            Id = newspaper.Id;
            Title = newspaper.Title;
            TitleSlug = newspaper.TitleSlug;
            Path = newspaper.Path;
            TvdbId = newspaper.TvdbId;
            TvMazeId = newspaper.TvMazeId;
            TmdbId = newspaper.TmdbId;
            ImdbId = newspaper.ImdbId;
            MalIds = newspaper.MalIds;
            AniListIds = newspaper.AniListIds;
            Type = newspaper.NewspaperType;
            Year = newspaper.Year;
            Genres = newspaper.Genres;
            Images = newspaper.Images.Select(i => new WebhookImage(i)).ToList();
            Tags = tags;
            OriginalLanguage = newspaper.OriginalLanguage;
            OriginalCountry = newspaper.OriginalCountry;
        }
    }
}
