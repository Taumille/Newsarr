using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource
{
    /// <summary>
    /// The single public metadata source. Routes to the concrete provider
    /// (TVDB or Wikidata) based on the series' <see cref="SeriesMetadataSource"/>
    /// and, for search, on the term prefix.
    /// </summary>
    public class MetadataSourceService : IProvideSeriesInfo, ISearchForNewSeries
    {
        private readonly Dictionary<SeriesMetadataSource, ISeriesInfoProvider> _infoProviders;
        private readonly Dictionary<SeriesMetadataSource, INewSeriesSearchProvider> _searchProviders;

        public MetadataSourceService(IEnumerable<ISeriesInfoProvider> infoProviders,
                                     IEnumerable<INewSeriesSearchProvider> searchProviders)
        {
            _infoProviders = infoProviders.ToDictionary(p => p.Source);
            _searchProviders = searchProviders.ToDictionary(p => p.Source);
        }

        public Tuple<Series, List<Episode>> GetSeriesInfo(int seriesId, SeriesMetadataSource source = SeriesMetadataSource.Tvdb)
        {
            return GetInfoProvider(source).GetSeriesInfo(seriesId);
        }

        public List<Series> SearchForNewSeries(string title)
        {
            var source = IsWikidataTerm(title) ? SeriesMetadataSource.Wikidata : SeriesMetadataSource.Tvdb;

            return GetSearchProvider(source).SearchForNewSeries(title);
        }

        public List<Series> SearchForNewSeriesByImdbId(string imdbId)
        {
            return GetSearchProvider(SeriesMetadataSource.Tvdb).SearchForNewSeriesByImdbId(imdbId);
        }

        public List<Series> SearchForNewSeriesByAniListId(int aniListId)
        {
            return GetSearchProvider(SeriesMetadataSource.Tvdb).SearchForNewSeriesByAniListId(aniListId);
        }

        public List<Series> SearchForNewSeriesByTmdbId(int tmdbId)
        {
            return GetSearchProvider(SeriesMetadataSource.Tvdb).SearchForNewSeriesByTmdbId(tmdbId);
        }

        public List<Series> SearchForNewSeriesByMyAnimeListId(int malId)
        {
            return GetSearchProvider(SeriesMetadataSource.Tvdb).SearchForNewSeriesByMyAnimeListId(malId);
        }

        private static bool IsWikidataTerm(string term)
        {
            if (term.IsNullOrWhiteSpace())
            {
                return false;
            }

            var lower = term.Trim().ToLowerInvariant();

            return lower.StartsWith("issn:") || lower.StartsWith("wd:") || lower.StartsWith("qid:");
        }

        private ISeriesInfoProvider GetInfoProvider(SeriesMetadataSource source)
        {
            if (!_infoProviders.TryGetValue(source, out var provider))
            {
                throw new InvalidOperationException($"No metadata provider registered for source '{source}'.");
            }

            return provider;
        }

        private INewSeriesSearchProvider GetSearchProvider(SeriesMetadataSource source)
        {
            if (!_searchProviders.TryGetValue(source, out var provider))
            {
                throw new InvalidOperationException($"No search provider registered for source '{source}'.");
            }

            return provider;
        }
    }
}
