using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource
{
    /// <summary>
    /// The single public metadata source. Routes to the concrete provider
    /// (currently only Wikidata) based on the series' <see cref="SeriesMetadataSource"/>.
    /// </summary>
    public class MetadataSourceService : IProvideSeriesInfo, ISearchForNewSeries
    {
        private const SeriesMetadataSource DefaultSource = SeriesMetadataSource.Wikidata;

        private readonly Dictionary<SeriesMetadataSource, ISeriesInfoProvider> _infoProviders;
        private readonly Dictionary<SeriesMetadataSource, INewSeriesSearchProvider> _searchProviders;

        public MetadataSourceService(IEnumerable<ISeriesInfoProvider> infoProviders,
                                     IEnumerable<INewSeriesSearchProvider> searchProviders)
        {
            _infoProviders = infoProviders.ToDictionary(p => p.Source);
            _searchProviders = searchProviders.ToDictionary(p => p.Source);
        }

        public Tuple<Series, List<Episode>> GetSeriesInfo(int seriesId, SeriesMetadataSource source = SeriesMetadataSource.Wikidata)
        {
            if (!_infoProviders.TryGetValue(source, out var provider))
            {
                throw new InvalidOperationException($"No metadata provider is registered for source '{source}'.");
            }

            return provider.GetSeriesInfo(seriesId);
        }

        public List<Series> SearchForNewSeries(string title)
        {
            return Search(provider => provider.SearchForNewSeries(title));
        }

        public List<Series> SearchForNewSeriesByImdbId(string imdbId)
        {
            return Search(provider => provider.SearchForNewSeriesByImdbId(imdbId));
        }

        public List<Series> SearchForNewSeriesByAniListId(int aniListId)
        {
            return Search(provider => provider.SearchForNewSeriesByAniListId(aniListId));
        }

        public List<Series> SearchForNewSeriesByTmdbId(int tmdbId)
        {
            return Search(provider => provider.SearchForNewSeriesByTmdbId(tmdbId));
        }

        public List<Series> SearchForNewSeriesByMyAnimeListId(int malId)
        {
            return Search(provider => provider.SearchForNewSeriesByMyAnimeListId(malId));
        }

        private List<Series> Search(Func<INewSeriesSearchProvider, List<Series>> search)
        {
            if (!_searchProviders.TryGetValue(DefaultSource, out var provider))
            {
                return new List<Series>();
            }

            return search(provider);
        }
    }
}
