interface IssueSearchPayload {
  issueId: number;
}

interface SeasonSearchPayload {
  newspaperId: number;
  seasonNumber: number;
}

type InteractiveSearchPayload = IssueSearchPayload | SeasonSearchPayload;

export default InteractiveSearchPayload;
