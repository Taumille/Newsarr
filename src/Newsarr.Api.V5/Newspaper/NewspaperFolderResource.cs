using NzbDrone.Core.Languages;

namespace Newsarr.Api.V5.Newspaper;

public class NewspaperFolderResource
{
    public required Language Language { get; set; }
    public required string Folder { get; set; }
}
