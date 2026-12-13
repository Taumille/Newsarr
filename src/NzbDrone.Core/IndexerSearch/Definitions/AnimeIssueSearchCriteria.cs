namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class AnimeIssueSearchCriteria : SearchCriteriaBase
    {
        public int AbsoluteIssueNumber { get; set; }
        public int IssueNumber { get; set; }
        public int SeasonNumber { get; set; }
        public bool IsSeasonSearch { get; set; }

        public override string ToString()
        {
            return $"[{Newspaper.Title} : S{SeasonNumber:00}E{IssueNumber:00} ({AbsoluteIssueNumber:00})]";
        }
    }
}
