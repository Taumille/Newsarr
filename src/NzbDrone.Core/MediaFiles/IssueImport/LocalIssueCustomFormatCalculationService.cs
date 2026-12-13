using System.Collections.Generic;
using System.IO;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport;

public interface ILocalIssueCustomFormatCalculationService
{
    public List<CustomFormat> ParseIssueCustomFormats(LocalIssue localIssue);
    public void UpdateIssueCustomFormats(LocalIssue localIssue);
}

public class LocalIssueCustomFormatCalculationService : ILocalIssueCustomFormatCalculationService
{
    private readonly IBuildFileNames _fileNameBuilder;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public LocalIssueCustomFormatCalculationService(IBuildFileNames fileNameBuilder, ICustomFormatCalculationService formatCalculator)
    {
        _fileNameBuilder = fileNameBuilder;
        _formatCalculator = formatCalculator;
    }

    public List<CustomFormat> ParseIssueCustomFormats(LocalIssue localIssue)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localIssue.Issues, localIssue.Newspaper, localIssue.ToIssueFile());
        return _formatCalculator.ParseCustomFormat(localIssue, fileNameUsedForCustomFormatCalculation);
    }

    public void UpdateIssueCustomFormats(LocalIssue localIssue)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localIssue.Issues, localIssue.Newspaper, localIssue.ToIssueFile());
        localIssue.CustomFormats = _formatCalculator.ParseCustomFormat(localIssue, fileNameUsedForCustomFormatCalculation);
        localIssue.FileNameUsedForCustomFormatCalculation = fileNameUsedForCustomFormatCalculation;
        localIssue.CustomFormatScore = localIssue.Newspaper.QualityProfile?.Value.CalculateCustomFormatScore(localIssue.CustomFormats) ?? 0;

        localIssue.OriginalFileNameCustomFormats = _formatCalculator.ParseCustomFormat(localIssue, Path.GetFileName(localIssue.Path));
        localIssue.OriginalFileNameCustomFormatScore = localIssue.Newspaper.QualityProfile?.Value.CalculateCustomFormatScore(localIssue.OriginalFileNameCustomFormats) ?? 0;
    }
}
