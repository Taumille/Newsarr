using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V3.Newspaper
{
    [V3ApiController("newspaper/import")]
    public class NewspaperImportController : Controller
    {
        private readonly IAddNewspaperService _addNewspaperService;

        public NewspaperImportController(IAddNewspaperService addNewspaperService)
        {
            _addNewspaperService = addNewspaperService;
        }

        [HttpPost]
        public object Import([FromBody] List<NewspaperResource> resource)
        {
            var newNewspaper = resource.ToModel();

            return _addNewspaperService.AddNewspaper(newNewspaper).ToResource();
        }
    }
}
