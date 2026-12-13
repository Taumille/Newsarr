using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Organizer
{
    public class NamingConfig : ModelBase
    {
        public static NamingConfig Default => new NamingConfig
        {
            RenameIssues = false,
            ReplaceIllegalCharacters = true,
            ColonReplacementFormat = ColonReplacementFormat.Smart,
            CustomColonReplacementFormat = string.Empty,
            MultiIssueStyle = MultiIssueStyle.PrefixedRange,
            StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}",
            DailyIssueFormat = "{Newspaper Title} - {Air-Date} - {Issue Title} {Quality Full}",
            AnimeIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}",
            NewspaperFolderFormat = "{Newspaper Title}",
            SeasonFolderFormat = "Season {season}",
            SpecialsFolderFormat = "Specials"
        };

        public bool RenameIssues { get; set; }
        public bool ReplaceIllegalCharacters { get; set; }
        public ColonReplacementFormat ColonReplacementFormat { get; set; }
        public string CustomColonReplacementFormat { get; set; }
        public MultiIssueStyle MultiIssueStyle { get; set; }
        public string StandardIssueFormat { get; set; }
        public string DailyIssueFormat { get; set; }
        public string AnimeIssueFormat { get; set; }
        public string NewspaperFolderFormat { get; set; }
        public string SeasonFolderFormat { get; set; }
        public string SpecialsFolderFormat { get; set; }
    }
}
