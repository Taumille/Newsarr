using Newsarr.Api.V5.CustomFormats;
using Newsarr.Api.V5.Issues;
using Newsarr.Api.V5.Newspaper;
using Newsarr.Http.REST;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;

namespace Newsarr.Api.V5.Parse;

public class ParseResource : RestResource
{
    public string? Title { get; set; }
    public ParsedIssueInfo? ParsedIssueInfo { get; set; }
    public NewspaperResource? Newspaper { get; set; }
    public List<IssueResource>? Issues { get; set; }
    public List<Language>? Languages { get; set; }
    public List<CustomFormatResource>? CustomFormats { get; set; }
    public int CustomFormatScore { get; set; }
}
