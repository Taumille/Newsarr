namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class AnimeIssueSearchCriteria : SearchCriteriaBase
    {
        public int AbsoluteIssueNumber { get; set; }
        public int IssueNumber { get; set; }

        public override string ToString()
        {
            return $"[{Newspaper.Title} : E{IssueNumber:00} ({AbsoluteIssueNumber:00})]";
        }
    }
}
