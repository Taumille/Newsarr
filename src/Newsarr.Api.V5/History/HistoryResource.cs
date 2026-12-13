using Newsarr.Api.V5.CustomFormats;
using Newsarr.Api.V5.Issues;
using Newsarr.Api.V5.Newspaper;
using Newsarr.Http.REST;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;

namespace Newsarr.Api.V5.History;

public class HistoryResource : RestResource
{
    public int IssueId { get; set; }
    public int NewspaperId { get; set; }
    public required string SourceTitle { get; set; }
    public required List<Language> Languages { get; set; }
    public required QualityModel Quality { get; set; }
    public required List<CustomFormatResource> CustomFormats { get; set; }
    public int CustomFormatScore { get; set; }
    public bool QualityCutoffNotMet { get; set; }
    public DateTime Date { get; set; }
    public string? DownloadId { get; set; }
    public IssueHistoryEventType EventType { get; set; }
    public required Dictionary<string, string> Data { get; set; }
    public IssueResource? Issue { get; set; }
    public NewspaperResource? Newspaper { get; set; }
}

public static class HistoryResourceMapper
{
    public static HistoryResource ToResource(this IssueHistory model, ICustomFormatCalculationService formatCalculator)
    {
        var customFormats = formatCalculator.ParseCustomFormat(model, model.Newspaper);
        var customFormatScore = model.Newspaper.QualityProfile.Value.CalculateCustomFormatScore(customFormats);

        return new HistoryResource
        {
            Id = model.Id,
            IssueId = model.IssueId,
            NewspaperId = model.NewspaperId,
            SourceTitle = model.SourceTitle,
            Languages = model.Languages,
            Quality = model.Quality,
            CustomFormats = customFormats.ToResource(false),
            CustomFormatScore = customFormatScore,
            Date = model.Date,
            DownloadId = model.DownloadId,
            EventType = model.EventType,
            Data = model.Data
        };
    }
}
