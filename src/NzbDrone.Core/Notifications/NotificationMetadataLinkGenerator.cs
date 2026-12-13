using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications;

public static class NotificationMetadataLinkGenerator
{
    public static List<NotificationMetadataLink> GenerateLinks(Newspaper newspaper, IEnumerable<int> metadataLinks)
    {
        var links = new List<NotificationMetadataLink>();

        if (newspaper == null)
        {
            return links;
        }

        foreach (var link in metadataLinks)
        {
            var linkType = (MetadataLinkType)link;

            if (linkType == MetadataLinkType.Imdb && newspaper.ImdbId.IsNotNullOrWhiteSpace())
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Imdb, "IMDb", $"https://www.imdb.com/title/{newspaper.ImdbId}"));
            }

            if (linkType == MetadataLinkType.Tvdb && newspaper.TvdbId > 0)
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Tvdb, "TVDb", $"http://www.thetvdb.com/?tab=newspaper&id={newspaper.TvdbId}"));
            }

            if (linkType == MetadataLinkType.Trakt && newspaper.TvdbId > 0)
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Trakt, "Trakt", $"http://trakt.tv/search/tvdb/{newspaper.TvdbId}?id_type=show"));
            }

            if (linkType == MetadataLinkType.Tvmaze && newspaper.TvMazeId > 0)
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Tvmaze, "TVMaze", $"http://www.tvmaze.com/shows/{newspaper.TvMazeId}/_"));
            }
        }

        return links;
    }
}
