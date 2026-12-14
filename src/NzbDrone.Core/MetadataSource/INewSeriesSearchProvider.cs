using System.Collections.Generic;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource
{
    /// <summary>
    /// A concrete search provider (TVDB, Wikidata, ...). The single public
    /// <see cref="ISearchForNewSeries"/> is implemented by
    /// <see cref="MetadataSourceService"/>, which routes to these.
    /// </summary>
    public interface INewSeriesSearchProvider
    {
        SeriesMetadataSource Source { get; }
        List<Series> SearchForNewSeries(string title);
        List<Series> SearchForNewSeriesByImdbId(string imdbId);
        List<Series> SearchForNewSeriesByAniListId(int aniListId);
        List<Series> SearchForNewSeriesByTmdbId(int tmdbId);
        List<Series> SearchForNewSeriesByMyAnimeListId(int malId);
    }
}
