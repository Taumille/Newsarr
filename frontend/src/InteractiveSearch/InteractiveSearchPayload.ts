interface IssueSearchPayload {
  issueId: number;
}

interface NewspaperSearchPayload {
  newspaperId: number;
}

type InteractiveSearchPayload = IssueSearchPayload | NewspaperSearchPayload;

export default InteractiveSearchPayload;
