using System;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class DailyIssueSearchCriteria : SearchCriteriaBase
    {
        public DateTime AirDate { get; set; }

        public override string ToString()
        {
            return string.Format("[{0} : {1:yyyy-MM-dd}]", Newspaper.Title, AirDate);
        }
    }
}
