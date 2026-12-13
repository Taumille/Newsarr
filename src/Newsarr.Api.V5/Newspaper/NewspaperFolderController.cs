using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V5.Newspaper;

[V5ApiController("newspaper")]
public class NewspaperFolderController : Controller
{
    private readonly INewspaperService _newspaperService;
    private readonly INewspaperTranslationService _newspaperTranslationService;
    private readonly IBuildFileNames _fileNameBuilder;

    public NewspaperFolderController(INewspaperService newspaperService, INewspaperTranslationService newspaperTranslationService, IBuildFileNames fileNameBuilder)
    {
        _newspaperService = newspaperService;
        _newspaperTranslationService = newspaperTranslationService;
        _fileNameBuilder = fileNameBuilder;
    }

    [HttpGet("{id:int}/folder")]
    [Produces("application/json")]
    public Ok<NewspaperFolderResource> GetFolder([FromRoute] int id, [FromQuery] int? language = null)
    {
        var newspaper = _newspaperService.GetNewspaper(id);
        var newspaperLanguage = language.HasValue
            ? Language.All.FirstOrDefault(l => l.Id == language.Value) ?? newspaper.Language
            : newspaper.Language;

        var title = newspaper.Title;

        if (newspaperLanguage != newspaper.Language)
        {
            var translation = _newspaperTranslationService.GetTranslations(id)
                .FirstOrDefault(t => t.Language == newspaperLanguage);

            if (translation?.Title.IsNotNullOrWhiteSpace() == true)
            {
                title = translation.Title;
            }
        }

        var folder = _fileNameBuilder.GetNewspaperFolder(newspaper, title);

        return TypedResults.Ok(new NewspaperFolderResource
        {
            Language = newspaperLanguage,
            Folder = folder
        });
    }
}
