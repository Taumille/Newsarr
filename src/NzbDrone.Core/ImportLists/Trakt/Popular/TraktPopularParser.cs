using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Trakt.Popular
{
    public class TraktPopularParser : TraktParser
    {
        private readonly TraktPopularSettings _settings;

        public TraktPopularParser(TraktPopularSettings settings)
        {
            _settings = settings;
        }

        public override IList<ImportListItemInfo> ParseResponse(ImportListResponse importResponse)
        {
            var listItems = new List<ImportListItemInfo>();

            if (!PreProcess(importResponse))
            {
                return listItems;
            }

            var traktNewspaper = _settings.TraktListType switch
            {
                (int)TraktPopularListType.Popular => STJson.Deserialize<List<TraktNewspaperResource>>(importResponse.HttpResponse.ResponseData),
                _ => STJson.Deserialize<List<TraktResponse>>(importResponse.HttpResponse.ResponseData).SelectList(c => c.Show)
            };

            // no newspaper were returned
            if (traktNewspaper == null)
            {
                return listItems;
            }

            foreach (var newspaper in traktNewspaper)
            {
                listItems.AddIfNotNull(new ImportListItemInfo
                {
                    Title = newspaper.Title,
                    TvdbId = newspaper.Ids.Tvdb.GetValueOrDefault(),
                });
            }

            return listItems;
        }
    }
}
