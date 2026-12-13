using System;
using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Qualities;

namespace NzbDrone.Core.Tv
{
    public class Newspaper : ModelBase
    {
        public Newspaper()
        {
            Images = new List<MediaCover.MediaCover>();
            Genres = new List<string>();
            Actors = new List<Actor>();
            SeasonTypes = new List<SeasonType>();
            Translations = new List<NewspaperTranslation>();
            Seasons = new List<Season>();
            Tags = new HashSet<int>();
            OriginalLanguage = Language.English;
            MalIds = new HashSet<int>();
            AniListIds = new HashSet<int>();
            PublicationDays = new List<int>();
        }

        public int TvdbId { get; set; }
        public int TvRageId { get; set; }
        public int TvMazeId { get; set; }
        public string ImdbId { get; set; }
        public int TmdbId { get; set; }
        public string Issn { get; set; }
        public string IssnL { get; set; }
        public PublicationIntervalType PublicationInterval { get; set; }
        public List<int> PublicationDays { get; set; }
        public HashSet<int> MalIds { get; set; }
        public HashSet<int> AniListIds { get; set; }
        public string Title { get; set; }
        public string CleanTitle { get; set; }
        public string SortTitle { get; set; }
        public NewspaperStatusType Status { get; set; }
        public string Overview { get; set; }
        public string AirTime { get; set; }
        public bool Monitored { get; set; }
        public NewItemMonitorTypes MonitorNewItems { get; set; }
        public int QualityProfileId { get; set; }
        public bool SeasonFolder { get; set; }
        public DateTime? LastInfoSync { get; set; }
        public int Runtime { get; set; }
        public List<MediaCover.MediaCover> Images { get; set; }
        public NewspaperTypes NewspaperType { get; set; }
        public string Network { get; set; }
        public bool UseSceneNumbering { get; set; }
        public string TitleSlug { get; set; }
        public string Path { get; set; }
        public string PendingPath { get; set; }
        public int Year { get; set; }
        public Ratings Ratings { get; set; }
        public List<string> Genres { get; set; }
        public List<Actor> Actors { get; set; }
        public string Certification { get; set; }
        public string RootFolderPath { get; set; }
        public DateTime Added { get; set; }
        public DateTime? FirstAired { get; set; }
        public DateTime? LastAired { get; set; }
        public LazyLoaded<QualityProfile> QualityProfile { get; set; }
        public Language Language { get; set; }
        public Language OriginalLanguage { get; set; }
        public string OriginalCountry { get; set; }
        public string OriginalTitle { get; set; }
        public string CleanOriginalTitle { get; set; }
        public string SeasonType { get; set; }
        public List<SeasonType> SeasonTypes { get; set; }
        public List<NewspaperTranslation> Translations { get; set; }
        public List<Season> Seasons { get; set; }
        public HashSet<int> Tags { get; set; }
        public AddNewspaperOptions AddOptions { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}][{1}]", TvdbId, Title.NullSafe());
        }

        public void ApplyChanges(Newspaper otherNewspaper)
        {
            TvdbId = otherNewspaper.TvdbId;

            Seasons = otherNewspaper.Seasons;
            Path = otherNewspaper.Path;
            QualityProfileId = otherNewspaper.QualityProfileId;

            SeasonFolder = otherNewspaper.SeasonFolder;
            Monitored = otherNewspaper.Monitored;
            MonitorNewItems = otherNewspaper.MonitorNewItems;

            NewspaperType = otherNewspaper.NewspaperType;
            RootFolderPath = otherNewspaper.RootFolderPath;
            Tags = otherNewspaper.Tags;
            AddOptions = otherNewspaper.AddOptions;

            Language = otherNewspaper.Language;
            SeasonType = otherNewspaper.SeasonType;
        }
    }
}
