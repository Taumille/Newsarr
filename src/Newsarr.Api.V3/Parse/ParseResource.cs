using System.Collections.Generic;
using Newsarr.Api.V3.CustomFormats;
using Newsarr.Api.V3.Episodes;
using Newsarr.Api.V3.Series;
using Newsarr.Http.REST;
using NzbDrone.Core.Languages;

namespace Newsarr.Api.V3.Parse
{
    public class ParseResource : RestResource
    {
        public string Title { get; set; }
        public ParsedEpisodeInfoResource ParsedEpisodeInfo { get; set; }
        public SeriesResource Series { get; set; }
        public List<EpisodeResource> Episodes { get; set; }
        public List<Language> Languages { get; set; }
        public List<CustomFormatResource> CustomFormats { get; set; }
        public int CustomFormatScore { get; set; }
    }
}
