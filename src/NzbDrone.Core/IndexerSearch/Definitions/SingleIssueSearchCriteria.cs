namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SingleIssueSearchCriteria : SearchCriteriaBase
    {
        public int IssueNumber { get; set; }
        public int SeasonNumber { get; set; }

        public override string ToString()
        {
            return string.Format("[{0} : S{1:00}E{2:00}]", Newspaper.Title, SeasonNumber, IssueNumber);
        }
    }
}
