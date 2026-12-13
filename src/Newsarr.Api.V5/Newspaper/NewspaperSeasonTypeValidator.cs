using FluentValidation.Validators;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V5.Newspaper;

public class NewspaperSeasonTypeValidator : PropertyValidator
{
    private readonly INewspaperRepository _newspaperRepository;
    private readonly IMediaFileService _mediaFileService;

    public NewspaperSeasonTypeValidator(INewspaperRepository newspaperRepository, IMediaFileService mediaFileService)
    {
        _newspaperRepository = newspaperRepository;
        _mediaFileService = mediaFileService;
    }

    protected override string GetDefaultMessageTemplate() => "Unable to change Season Type for a newspaper with issue files";

    protected override bool IsValid(PropertyValidatorContext context)
    {
        if (context.PropertyValue is not string seasonType)
        {
            return true;
        }

        if (context.InstanceToValidate is not NewspaperResource newspaperResource || newspaperResource.Id == 0)
        {
            return true;
        }

        var newspaper = _newspaperRepository.Find(newspaperResource.Id);

        if (newspaper == null || newspaper.SeasonType == seasonType)
        {
            return true;
        }

        return _mediaFileService.GetFilesByNewspaper(newspaper.Id).Count == 0;
    }
}
