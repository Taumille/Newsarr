using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace Newsarr.Api.V5.Release;

public class ParsedIssueInfoResource
{
    public QualityModel? Quality { get; set; }
    public string? ReleaseGroup { get; set; }
    public string? ReleaseHash { get; set; }
    public bool FullSeason { get; set; }
    public List<int> SeasonNumbers { get; set; } = [];
    public string? AirDate { get; set; }
    public string? NewspaperTitle { get; set; }
    public int[] IssueNumbers { get; set; } = [];
    public int[] AbsoluteIssueNumbers { get; set; } = [];
    public bool IsDaily { get; set; }
    public bool IsAbsoluteNumbering { get; set; }
    public bool IsPossibleSpecialIssue { get; set; }
    public bool Special { get; set; }
}

public static class ParsedIssueInfoResourceMapper
{
    public static ParsedIssueInfoResource ToResource(this ParsedIssueInfo parsedIssueInfo)
    {
        return new ParsedIssueInfoResource
        {
            Quality = parsedIssueInfo.Quality,
            ReleaseGroup = parsedIssueInfo.ReleaseGroup,
            ReleaseHash = parsedIssueInfo.ReleaseHash,
            FullSeason = parsedIssueInfo.FullSeason,
            SeasonNumbers = parsedIssueInfo.SeasonNumbers,
            AirDate = parsedIssueInfo.AirDate,
            NewspaperTitle = parsedIssueInfo.NewspaperTitle,
            IssueNumbers = parsedIssueInfo.IssueNumbers,
            AbsoluteIssueNumbers = parsedIssueInfo.AbsoluteIssueNumbers,
            IsDaily = parsedIssueInfo.IsDaily,
            IsAbsoluteNumbering = parsedIssueInfo.IsAbsoluteNumbering,
            IsPossibleSpecialIssue = parsedIssueInfo.IsPossibleSpecialIssue,
            Special = parsedIssueInfo.Special,
        };
    }
}
