using System.Linq;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SpecialIssueSearchCriteria : SearchCriteriaBase
    {
        public string[] IssueQueryTitles { get; set; }

        public override string ToString()
        {
            var issueTitles = IssueQueryTitles.ToList();

            if (issueTitles.Count > 0)
            {
                return $"[{Newspaper.Title} ({Newspaper.NewspaperType})] Specials";
            }

            return $"[{Newspaper.Title} ({Newspaper.NewspaperType}): {string.Join(",", IssueQueryTitles)}]";
        }
    }
}
