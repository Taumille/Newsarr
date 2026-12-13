using System;
using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource
{
    public interface IProvideNewspaperInfo
    {
        Tuple<Newspaper, List<Issue>> GetNewspaperInfo(int tvdbNewspaperId, Language language, string seasonType);
    }
}
