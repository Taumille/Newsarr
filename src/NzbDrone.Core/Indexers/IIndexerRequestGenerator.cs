using NzbDrone.Core.IndexerSearch.Definitions;

namespace NzbDrone.Core.Indexers
{
    public interface IIndexerRequestGenerator
    {
        IndexerPageableRequestChain GetRecentRequests();
        IndexerPageableRequestChain GetSearchRequests(SingleIssueSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(DailyIssueSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(AnimeIssueSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(SpecialIssueSearchCriteria searchCriteria);
    }
}
