namespace NzbDrone.Core.Tv
{
    /// <summary>
    /// Which metadata provider a series/publication came from. Kept on the model
    /// so refresh and add can route to the right provider while TVDB and Wikidata
    /// coexist.
    /// </summary>
    public enum SeriesMetadataSource
    {
        Tvdb = 0,
        Wikidata = 1
    }
}
