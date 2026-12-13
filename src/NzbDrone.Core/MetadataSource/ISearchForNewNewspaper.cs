using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource
{
    public interface ISearchForNewNewspaper
    {
        List<Newspaper> SearchForNewNewspaper(string title, Language language);
        List<Newspaper> SearchForNewNewspaperByImdbId(string imdbId, Language language);
        List<Newspaper> SearchForNewNewspaperByAniListId(int aniListId, Language language);
        List<Newspaper> SearchForNewNewspaperByTmdbId(int tmdbId, Language language);
        List<Newspaper> SearchForNewNewspaperByMyAnimeListId(int malId, Language language);
    }
}
