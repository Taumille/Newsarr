using System;
using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Tv
{
    public class Issue : ModelBase, IComparable
    {
        public Issue()
        {
            Images = new List<MediaCover.MediaCover>();
        }

        public const string AIR_DATE_FORMAT = "yyyy-MM-dd";

        public int NewspaperId { get; set; }
        public int TvdbId { get; set; }
        public int IssueFileId { get; set; }
        public int SeasonNumber { get; set; }
        public int IssueNumber { get; set; }
        public string Title { get; set; }
        public string AirDate { get; set; }
        public DateTime? AirDateUtc { get; set; }
        public string Overview { get; set; }
        public bool Monitored { get; set; }
        public int? AbsoluteIssueNumber { get; set; }
        public int? SceneAbsoluteIssueNumber { get; set; }
        public int? SceneSeasonNumber { get; set; }
        public int? SceneIssueNumber { get; set; }
        public int? AiredAfterSeasonNumber { get; set; }
        public int? AiredBeforeSeasonNumber { get; set; }
        public int? AiredBeforeIssueNumber { get; set; }
        public bool UnverifiedSceneNumbering { get; set; }
        public Ratings Ratings { get; set; }
        public List<MediaCover.MediaCover> Images { get; set; }
        public DateTime? LastSearchTime { get; set; }
        public int Runtime { get; set; }
        public string FinaleType { get; set; }

        public string NewspaperTitle { get; private set; }

        public LazyLoaded<IssueFile> IssueFile { get; set; }

        public Newspaper Newspaper { get; set; }

        public bool HasFile => IssueFileId > 0;
        public bool AbsoluteIssueNumberAdded { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}]{1}", Id, Title.NullSafe());
        }

        public int CompareTo(object obj)
        {
            var other = (Issue)obj;

            if (SeasonNumber > other.SeasonNumber)
            {
                return 1;
            }

            if (SeasonNumber < other.SeasonNumber)
            {
                return -1;
            }

            if (IssueNumber > other.IssueNumber)
            {
                return 1;
            }

            if (IssueNumber < other.IssueNumber)
            {
                return -1;
            }

            return 0;
        }
    }
}
