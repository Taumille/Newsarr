using System.Collections.Generic;

namespace Newsarr.Api.V3.Newspaper
{
    public class NewspaperEditorDeleteResource
    {
        public List<int> NewspaperIds { get; set; }
        public bool DeleteFiles { get; set; }
    }
}
