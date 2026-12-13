using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V5.Newspaper
{
    [V5ApiController("newspaper/import")]
    public class NewspaperImportController : Controller
    {
        private readonly IAddNewspaperService _addNewspaperService;

        public NewspaperImportController(IAddNewspaperService addNewspaperService)
        {
            _addNewspaperService = addNewspaperService;
        }

        [HttpPost]
        [Consumes("application/json")]
        [Produces("application/json")]
        public Ok<List<NewspaperResource>> Import([FromBody] List<NewspaperResource> resource)
        {
            var newNewspaper = resource.ToModel();

            return TypedResults.Ok(_addNewspaperService.AddNewspaper(newNewspaper).ToResource());
        }
    }
}
