using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SameIssuesSpecification
    {
        private readonly IIssueService _issueService;

        public SameIssuesSpecification(IIssueService issueService)
        {
            _issueService = issueService;
        }

        public bool IsSatisfiedBy(List<Issue> issues)
        {
            var issueIds = issues.SelectList(e => e.Id);
            var issueFileIds = issues.Where(c => c.IssueFileId != 0).Select(c => c.IssueFileId).Distinct();

            foreach (var issueFileId in issueFileIds)
            {
                var issuesInFile = _issueService.GetIssuesByFileId(issueFileId);

                if (issuesInFile.Select(e => e.Id).Except(issueIds).Any())
                {
                    return false;
                }
            }

            return true;
        }
    }
}
