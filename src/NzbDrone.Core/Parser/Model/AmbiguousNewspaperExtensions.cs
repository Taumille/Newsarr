using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser.Model
{
    public static class AmbiguousNewspaperExtensions
    {
        public static bool IsAmbiguous(this List<Newspaper> newspaper)
        {
            return newspaper is { Count: > 1 };
        }

        public static string ToAmbiguousNewspaperMessage(this List<Newspaper> newspaper)
        {
            return $"Matches multiple newspaper: {string.Join(", ", newspaper.Select(s => s.Title))}";
        }
    }
}
