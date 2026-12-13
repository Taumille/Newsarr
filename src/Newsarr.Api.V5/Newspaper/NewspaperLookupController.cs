using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using Newsarr.Http.REST;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.NewspaperStats;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser;

namespace Newsarr.Api.V5.Newspaper;

[V5ApiController("newspaper/lookup")]
public class NewspaperLookupController : Controller
{
    private readonly ISearchForNewNewspaper _searchProxy;
    private readonly IBuildFileNames _fileNameBuilder;
    private readonly IMapCoversToLocal _coverMapper;
    private readonly IImportListExclusionService _importListExclusionService;
    private readonly IConfigService _configService;

    public NewspaperLookupController(ISearchForNewNewspaper searchProxy, IBuildFileNames fileNameBuilder, IMapCoversToLocal coverMapper, IImportListExclusionService importListExclusionService, IConfigService configService)
    {
        _searchProxy = searchProxy;
        _fileNameBuilder = fileNameBuilder;
        _coverMapper = coverMapper;
        _importListExclusionService = importListExclusionService;
        _configService = configService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<IEnumerable<NewspaperResource>> Search([FromQuery] string term, [FromQuery] int? language = null)
    {
        var languageId = language ?? _configService.PreferredMetadataLanguage;
        var searchLanguage = Language.All.FirstOrDefault(l => l.Id == languageId);

        if (searchLanguage == null || IsoLanguages.Get(searchLanguage) == null)
        {
            throw new BadRequestException($"Invalid language: {languageId}");
        }

        var tvDbResults = _searchProxy.SearchForNewNewspaper(term, searchLanguage);
        return TypedResults.Ok(MapToResource(tvDbResults));
    }

    private IEnumerable<NewspaperResource> MapToResource(IEnumerable<NzbDrone.Core.Tv.Newspaper> newspaper)
    {
        foreach (var currentNewspaper in newspaper)
        {
            var resource = currentNewspaper.ToResource();

            _coverMapper.ConvertToLocalUrls(resource.Id, resource.Images, resource.Added);

            var poster = currentNewspaper.Images.FirstOrDefault(c => c.CoverType == MediaCoverTypes.Poster);

            if (poster != null)
            {
                resource.RemotePoster = poster.RemoteUrl;
            }

            resource.Folder = _fileNameBuilder.GetNewspaperFolder(currentNewspaper);
            resource.Folders = [];
            resource.Statistics = new NewspaperStatistics().ToResource(resource.Seasons);
            resource.IsExcluded = _importListExclusionService.FindByTvdbId(currentNewspaper.TvdbId) is not null;

            foreach (var translation in currentNewspaper.Translations)
            {
                resource.Folders.Add(new NewspaperFolderResource
                {
                    Language = translation.Language,
                    Folder = _fileNameBuilder.GetNewspaperFolder(currentNewspaper, translation.Title)
                });
            }

            yield return resource;
        }
    }
}
