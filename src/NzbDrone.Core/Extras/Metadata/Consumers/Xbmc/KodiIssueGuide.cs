using System.Text.Json.Serialization;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Xbmc
{
    public class KodiIssueGuide
    {
        [JsonPropertyName("tvdb")]
        public string Tvdb { get; set; }

        [JsonPropertyName("tvmaze")]
        public string TvMaze { get; set; }

        [JsonPropertyName("tvrage")]
        public string TvRage { get; set; }

        [JsonPropertyName("tmdb")]
        public string Tmdb { get; set; }

        [JsonPropertyName("imdb")]
        public string Imdb { get; set; }

        public KodiIssueGuide()
        {
        }

        public KodiIssueGuide(Newspaper newspaper)
        {
            Tvdb = newspaper.TvdbId.ToString();
            TvMaze = newspaper.TvMazeId > 0 ? newspaper.TvMazeId.ToString() : null;
            TvRage = newspaper.TvRageId > 0 ? newspaper.TvRageId.ToString() : null;
            Tmdb = newspaper.TmdbId > 0 ? newspaper.TmdbId.ToString() : null;
            Imdb = newspaper.ImdbId;
        }
    }
}
