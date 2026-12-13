using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Http;
using Newsarr.Http.REST;
using Newsarr.Http.REST.Attributes;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Organizer;

namespace Newsarr.Api.V5.Settings;

[V5ApiController("settings/naming")]
public class NamingSettingsController : RestController<NamingSettingsResource>
{
    private readonly INamingConfigService _namingConfigService;
    private readonly IFilenameSampleService _filenameSampleService;
    private readonly IFilenameValidationService _filenameValidationService;

    public NamingSettingsController(INamingConfigService namingConfigService,
                              IFilenameSampleService filenameSampleService,
                              IFilenameValidationService filenameValidationService)
    {
        _namingConfigService = namingConfigService;
        _filenameSampleService = filenameSampleService;
        _filenameValidationService = filenameValidationService;

        SharedValidator.RuleFor(c => c.MultiIssueStyle).InclusiveBetween(0, 5);
        SharedValidator.RuleFor(c => c.StandardIssueFormat).ValidIssueFormat();
        SharedValidator.RuleFor(c => c.DailyIssueFormat).ValidDailyIssueFormat();
        SharedValidator.RuleFor(c => c.AnimeIssueFormat).ValidAnimeIssueFormat();
        SharedValidator.RuleFor(c => c.NewspaperFolderFormat).ValidNewspaperFolderFormat();
        SharedValidator.RuleFor(c => c.SeasonFolderFormat).ValidSeasonFolderFormat();
        SharedValidator.RuleFor(c => c.SpecialsFolderFormat).ValidSpecialsFolderFormat();
        SharedValidator.RuleFor(c => c.CustomColonReplacementFormat).ValidCustomColonReplacement().When(c => c.ColonReplacementFormat == (int)ColonReplacementFormat.Custom);
    }

    protected override NamingSettingsResource GetResourceById(int id)
    {
        return _namingConfigService.GetConfig().ToResource();
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<NamingSettingsResource> GetNamingConfig()
    {
        return TypedResults.Ok(GetResourceById(1));
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<NamingSettingsResource>, NotFound> UpdateNamingConfig([FromBody] NamingSettingsResource resource)
    {
        var nameSpec = resource.ToModel();
        ValidateFormatResult(nameSpec);

        _namingConfigService.Save(nameSpec);

        return TypedAccepted(resource.Id);
    }

    [HttpGet("examples")]
    [Produces("application/json")]
    public Ok<NamingExampleResource> GetExamples([FromQuery] NamingSettingsResource settings)
    {
        if (settings.Id == 0)
        {
            settings = GetResourceById(1);
        }

        var nameSpec = settings.ToModel();
        var sampleResource = new NamingExampleResource();

        var singleIssueSampleResult = _filenameSampleService.GetStandardSample(nameSpec);
        var multiIssueSampleResult = _filenameSampleService.GetMultiIssueSample(nameSpec);
        var dailyIssueSampleResult = _filenameSampleService.GetDailySample(nameSpec);
        var animeIssueSampleResult = _filenameSampleService.GetAnimeSample(nameSpec);
        var animeMultiIssueSampleResult = _filenameSampleService.GetAnimeMultiIssueSample(nameSpec);

        sampleResource.SingleIssueExample = _filenameValidationService.ValidateStandardFilename(singleIssueSampleResult) != null
                ? null
                : singleIssueSampleResult.FileName;

        sampleResource.MultiIssueExample = _filenameValidationService.ValidateStandardFilename(multiIssueSampleResult) != null
                ? null
                : multiIssueSampleResult.FileName;

        sampleResource.DailyIssueExample = _filenameValidationService.ValidateDailyFilename(dailyIssueSampleResult) != null
                ? null
                : dailyIssueSampleResult.FileName;

        sampleResource.AnimeIssueExample = _filenameValidationService.ValidateAnimeFilename(animeIssueSampleResult) != null
                ? null
                : animeIssueSampleResult.FileName;

        sampleResource.AnimeMultiIssueExample = _filenameValidationService.ValidateAnimeFilename(animeMultiIssueSampleResult) != null
                ? null
                : animeMultiIssueSampleResult.FileName;

        sampleResource.NewspaperFolderExample = nameSpec.NewspaperFolderFormat.IsNullOrWhiteSpace()
            ? null
            : _filenameSampleService.GetNewspaperFolderSample(nameSpec);

        sampleResource.SeasonFolderExample = nameSpec.SeasonFolderFormat.IsNullOrWhiteSpace()
            ? null
            : _filenameSampleService.GetSeasonFolderSample(nameSpec);

        sampleResource.SpecialsFolderExample = nameSpec.SpecialsFolderFormat.IsNullOrWhiteSpace()
            ? null
            : _filenameSampleService.GetSpecialsFolderSample(nameSpec);

        return TypedResults.Ok(sampleResource);
    }

    private void ValidateFormatResult(NamingConfig nameSpec)
    {
        var singleIssueSampleResult = _filenameSampleService.GetStandardSample(nameSpec);
        var multiIssueSampleResult = _filenameSampleService.GetMultiIssueSample(nameSpec);
        var dailyIssueSampleResult = _filenameSampleService.GetDailySample(nameSpec);
        var animeIssueSampleResult = _filenameSampleService.GetAnimeSample(nameSpec);
        var animeMultiIssueSampleResult = _filenameSampleService.GetAnimeMultiIssueSample(nameSpec);

        var singleIssueValidationResult = _filenameValidationService.ValidateStandardFilename(singleIssueSampleResult);
        var multiIssueValidationResult = _filenameValidationService.ValidateStandardFilename(multiIssueSampleResult);
        var dailyIssueValidationResult = _filenameValidationService.ValidateDailyFilename(dailyIssueSampleResult);
        var animeIssueValidationResult = _filenameValidationService.ValidateAnimeFilename(animeIssueSampleResult);
        var animeMultiIssueValidationResult = _filenameValidationService.ValidateAnimeFilename(animeMultiIssueSampleResult);

        var validationFailures = new List<ValidationFailure>();

        validationFailures.AddIfNotNull(singleIssueValidationResult);
        validationFailures.AddIfNotNull(multiIssueValidationResult);
        validationFailures.AddIfNotNull(dailyIssueValidationResult);
        validationFailures.AddIfNotNull(animeIssueValidationResult);
        validationFailures.AddIfNotNull(animeMultiIssueValidationResult);

        if (validationFailures.Any())
        {
            throw new ValidationException(validationFailures.DistinctBy(v => v.PropertyName).ToArray());
        }
    }
}
