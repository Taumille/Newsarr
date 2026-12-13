using NzbDrone.Core.Languages;

namespace Newsarr.Api.V3.Newspaper
{
    public class NewspaperFolderResource
    {
        public Language Language { get; set; }
        public string Folder { get; set; }
    }
}
