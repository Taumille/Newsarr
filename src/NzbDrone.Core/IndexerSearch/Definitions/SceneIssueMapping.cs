using System.Collections.Generic;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SceneIssueMapping
    {
        public Issue Issue { get; set; }
        public SearchMode SearchMode { get; set; }
        public List<string> SceneTitles { get; set; }
        public List<string> SeasonSceneTitles { get; set; }
        public int SeasonNumber { get; set; }
        public int IssueNumber { get; set; }
        public int? AbsoluteIssueNumber { get; set; }

        public override int GetHashCode()
        {
            return SearchMode.GetHashCode() ^ SeasonNumber.GetHashCode() ^ IssueNumber.GetHashCode();
        }

        public override bool Equals(object obj)
        {
            var other = obj as SceneIssueMapping;

            if (object.ReferenceEquals(other, null))
            {
                return false;
            }

            return SeasonNumber == other.SeasonNumber && IssueNumber == other.IssueNumber && SearchMode == other.SearchMode;
        }
    }
}
