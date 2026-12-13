using System.Collections.Generic;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser.Model
{
    public class FindNewspaperResult
    {
        public Newspaper Newspaper { get; set; }
        public NewspaperMatchType MatchType { get; set; }
        public List<Newspaper> AmbiguousNewspaper { get; set; } = new List<Newspaper>();

        public FindNewspaperResult(Newspaper newspaper, NewspaperMatchType matchType)
        {
            Newspaper = newspaper;
            MatchType = matchType;
        }
    }

    public enum NewspaperMatchType
    {
        Unknown = 0,
        Title = 1,
        Alias = 2,
        Id = 3
    }
}
