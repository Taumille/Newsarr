namespace Newsarr.Api.V5.Newspaper;

public class NewspaperEditorDeleteResource
{
    public List<int> NewspaperIds { get; set; } = [];
    public bool DeleteFiles { get; set; }
}
