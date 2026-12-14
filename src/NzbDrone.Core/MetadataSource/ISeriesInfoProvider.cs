using System;
using System.Collections.Generic;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource
{
    /// <summary>
    /// A concrete metadata provider (TVDB, Wikidata, ...). The single public
    /// <see cref="IProvideSeriesInfo"/> is implemented by
    /// <see cref="MetadataSourceService"/>, which routes to these.
    /// </summary>
    public interface ISeriesInfoProvider
    {
        SeriesMetadataSource Source { get; }
        Tuple<Series, List<Episode>> GetSeriesInfo(int seriesId);
    }
}
