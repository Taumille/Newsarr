namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SingleIssueSearchCriteria : SearchCriteriaBase
    {
        public int IssueNumber { get; set; }

        public override string ToString()
        {
            return string.Format("[{0} : E{1:00}]", Newspaper.Title, IssueNumber);
        }
    }
}
