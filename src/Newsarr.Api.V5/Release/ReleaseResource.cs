using Newsarr.Api.V5.CustomFormats;
using Newsarr.Api.V5.Newspaper;
using Newsarr.Http.REST;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V5.Release;

public class ReleaseResource : RestResource
{
    public ParsedIssueInfoResource? ParsedInfo { get; set; }
    public ReleaseInfoResource? Release { get; set; }
    public ReleaseDecisionResource? Decision { get; set; }
    public ReleaseHistoryResource? History { get; set; }
    public int QualityWeight { get; set; }
    public List<Language> Languages { get; set; } = [];
    public int? MappedSeasonNumber { get; set; }
    public int[] MappedIssueNumbers { get; set; } = [];
    public int[] MappedAbsoluteIssueNumbers { get; set; } = [];
    public int? MappedNewspaperId { get; set; }
    public IEnumerable<ReleaseIssueResource> MappedIssueInfo { get; set; } = [];
    public bool IssueRequested { get; set; }
    public bool DownloadAllowed { get; set; }
    public int ReleaseWeight { get; set; }
    public List<CustomFormatResource>? CustomFormats { get; set; }
    public int CustomFormatScore { get; set; }
    public AlternateTitleResource? SceneMapping { get; set; }
}

public static class ReleaseResourceMapper
{
    public static ReleaseResource ToResource(this DownloadDecision model)
    {
        var releaseInfo = model.RemoteIssue.Release;
        var parsedIssueInfo = model.RemoteIssue.ParsedIssueInfo;
        var remoteIssue = model.RemoteIssue;

        return new ReleaseResource
        {
            ParsedInfo = parsedIssueInfo.ToResource(),
            Release = releaseInfo.ToResource(),
            Decision = new ReleaseDecisionResource(model),

            Languages = remoteIssue.Languages,
            MappedNewspaperId = remoteIssue.Newspaper?.Id,
            MappedSeasonNumber = remoteIssue.Issues.FirstOrDefault()?.SeasonNumber,
            MappedIssueNumbers = remoteIssue.Issues.Select(v => v.IssueNumber).ToArray(),
            MappedAbsoluteIssueNumbers = remoteIssue.Issues.Where(v => v.AbsoluteIssueNumber.HasValue).Select(v => v.AbsoluteIssueNumber!.Value).ToArray(),
            MappedIssueInfo = remoteIssue.Issues.Select(v => new ReleaseIssueResource(v)),
            IssueRequested = remoteIssue.IssueRequested,
            DownloadAllowed = remoteIssue.DownloadAllowed,
            CustomFormatScore = remoteIssue.CustomFormatScore,
            CustomFormats = remoteIssue.CustomFormats?.ToResource(false),
            SceneMapping = remoteIssue.SceneMapping?.ToResource(),
        };
    }

    public static ReleaseResource MapDecision(this DownloadDecision decision, int initialWeight, QualityProfile profile)
    {
        var release = decision.ToResource();

        release.ReleaseWeight = initialWeight;

        if (release.ParsedInfo?.Quality == null)
        {
            release.QualityWeight = 0;
        }
        else
        {
            release.QualityWeight = profile.GetIndex(release.ParsedInfo.Quality.Quality).Index * 100;
            release.QualityWeight += release.ParsedInfo.Quality.Revision.Real * 10;
            release.QualityWeight += release.ParsedInfo.Quality.Revision.Version;
        }

        return release;
    }
}

public class ReleaseIssueResource
{
    public int Id { get; set; }
    public int SeasonNumber { get; set; }
    public int IssueNumber { get; set; }
    public int? AbsoluteIssueNumber { get; set; }
    public string? Title { get; set; }

    public ReleaseIssueResource()
    {
    }

    public ReleaseIssueResource(Issue issue)
    {
        Id = issue.Id;
        SeasonNumber = issue.SeasonNumber;
        IssueNumber = issue.IssueNumber;
        AbsoluteIssueNumber = issue.AbsoluteIssueNumber;
        Title = issue.Title;
    }
}
