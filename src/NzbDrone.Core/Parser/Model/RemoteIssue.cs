using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser.Model
{
    public class RemoteIssue
    {
        public ReleaseInfo Release { get; set; }
        public ParsedIssueInfo ParsedIssueInfo { get; set; }
        public SceneMapping SceneMapping { get; set; }
        public int? MappedSeasonNumber { get; set; }
        public Newspaper Newspaper { get; set; }
        public List<Newspaper> AmbiguousNewspaper { get; set; } = new List<Newspaper>();
        public List<Issue> Issues { get; set; }
        public bool IssueRequested { get; set; }
        public bool DownloadAllowed { get; set; }
        public TorrentSeedConfiguration SeedConfiguration { get; set; }
        public List<CustomFormat> CustomFormats { get; set; }
        public int CustomFormatScore { get; set; }
        public NewspaperMatchType NewspaperMatchType { get; set; }
        public List<Language> Languages { get; set; }
        public ReleaseSourceType ReleaseSource { get; set; }

        public RemoteIssue()
        {
            Issues = new List<Issue>();
            CustomFormats = new List<CustomFormat>();
            Languages = new List<Language>();
        }

        public bool IsRecentIssue()
        {
            return Issues.Any(e => e.AirDateUtc >= DateTime.UtcNow.Date.AddDays(-14));
        }

        public override string ToString()
        {
            return Release.Title;
        }
    }

    public enum ReleaseSourceType
    {
        Unknown = 0,
        Rss = 1,
        Search = 2,
        UserInvokedSearch = 3,
        InteractiveSearch = 4,
        ReleasePush = 5
    }
}
