using Newsarr.Http.REST;

namespace Newsarr.Api.V3.Config
{
    public class NamingConfigResource : RestResource
    {
        public bool RenameIssues { get; set; }
        public bool ReplaceIllegalCharacters { get; set; }
        public int ColonReplacementFormat { get; set; }
        public string CustomColonReplacementFormat { get; set; }
        public int MultiIssueStyle { get; set; }
        public string StandardIssueFormat { get; set; }
        public string DailyIssueFormat { get; set; }
        public string AnimeIssueFormat { get; set; }
        public string NewspaperFolderFormat { get; set; }
        public string SeasonFolderFormat { get; set; }
        public string SpecialsFolderFormat { get; set; }
    }
}
