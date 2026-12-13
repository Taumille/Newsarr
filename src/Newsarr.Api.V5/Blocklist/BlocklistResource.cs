using Newsarr.Api.V5.CustomFormats;
using Newsarr.Api.V5.Newspaper;
using Newsarr.Http.REST;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;

namespace Newsarr.Api.V5.Blocklist;

public class BlocklistResource : RestResource
{
    public int NewspaperId { get; set; }
    public required List<int> IssueIds { get; set; }
    public required string SourceTitle { get; set; }
    public required List<Language> Languages { get; set; }
    public required QualityModel Quality { get; set; }
    public required List<CustomFormatResource> CustomFormats { get; set; }
    public DateTime Date { get; set; }
    public DownloadProtocol Protocol { get; set; }
    public string? Indexer { get; set; }
    public string? Message { get; set; }
    public string? Source { get; set; }

    public required NewspaperResource Newspaper { get; set; }
}

public static class BlocklistResourceMapper
{
    public static BlocklistResource MapToResource(this NzbDrone.Core.Blocklisting.Blocklist model, ICustomFormatCalculationService formatCalculator)
    {
        return new BlocklistResource
        {
            Id = model.Id,
            NewspaperId = model.NewspaperId,
            IssueIds = model.IssueIds,
            SourceTitle = model.SourceTitle,
            Languages = model.Languages,
            Quality = model.Quality,
            CustomFormats = formatCalculator.ParseCustomFormat(model, model.Newspaper).ToResource(false),
            Date = model.Date,
            Protocol = model.Protocol,
            Indexer = model.Indexer,
            Message = model.Message,
            Source = model.Source,
            Newspaper = model.Newspaper.ToResource()
        };
    }
}
