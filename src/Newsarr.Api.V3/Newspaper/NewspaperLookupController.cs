using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using Newsarr.Http.REST;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.NewspaperStats;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser;

namespace Newsarr.Api.V3.Newspaper
{
    [V3ApiController("newspaper/lookup")]
    public class NewspaperLookupController : Controller
    {
        private readonly ISearchForNewNewspaper _searchProxy;
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IMapCoversToLocal _coverMapper;

        public NewspaperLookupController(ISearchForNewNewspaper searchProxy, IBuildFileNames fileNameBuilder, IMapCoversToLocal coverMapper)
        {
            _searchProxy = searchProxy;
            _fileNameBuilder = fileNameBuilder;
            _coverMapper = coverMapper;
        }

        [HttpGet]
        public IEnumerable<NewspaperResource> Search([FromQuery] string term, [FromQuery] int? language = null)
        {
            var languageId = language ?? Language.English.Id;
            var searchLanguage = Language.All.FirstOrDefault(l => l.Id == languageId);

            if (searchLanguage == null || IsoLanguages.Get(searchLanguage) == null)
            {
                throw new BadRequestException($"Invalid language: {languageId}");
            }

            var tvDbResults = _searchProxy.SearchForNewNewspaper(term, searchLanguage);
            return MapToResource(tvDbResults);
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
                resource.Folders = new List<NewspaperFolderResource>();
                resource.Statistics = new NewspaperStatistics().ToResource(resource.Seasons);
                resource.Translations = currentNewspaper.Translations.ToResource();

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
}
