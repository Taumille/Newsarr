using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V3.Newspaper;

[V3ApiController("newspaper")]
public class NewspaperFolderController : Controller
{
    private readonly INewspaperService _newspaperService;
    private readonly IBuildFileNames _fileNameBuilder;

    public NewspaperFolderController(INewspaperService newspaperService, IBuildFileNames fileNameBuilder)
    {
        _newspaperService = newspaperService;
        _fileNameBuilder = fileNameBuilder;
    }

    [HttpGet("{id}/folder")]
    public object GetFolder([FromRoute] int id)
    {
        var newspaper = _newspaperService.GetNewspaper(id);
        var folder = _fileNameBuilder.GetNewspaperFolder(newspaper);

        return new
        {
            folder
        };
    }
}
