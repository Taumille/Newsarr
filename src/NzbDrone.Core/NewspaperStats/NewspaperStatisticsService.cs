using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.NewspaperStats
{
    public interface INewspaperStatisticsService
    {
        List<NewspaperStatistics> NewspaperStatistics();
        NewspaperStatistics NewspaperStatistics(int newspaperId, int qualityProfileId);
    }

    public class NewspaperStatisticsService : INewspaperStatisticsService
    {
        private readonly INewspaperStatisticsRepository _newspaperStatisticsRepository;
        private readonly INewspaperService _newspaperService;
        private readonly IQualityProfileService _qualityProfileService;

        public NewspaperStatisticsService(INewspaperStatisticsRepository newspaperStatisticsRepository,
                                       INewspaperService newspaperService,
                                       IQualityProfileService qualityProfileService)
        {
            _newspaperStatisticsRepository = newspaperStatisticsRepository;
            _newspaperService = newspaperService;
            _qualityProfileService = qualityProfileService;
        }

        public List<NewspaperStatistics> NewspaperStatistics()
        {
            var seasonStatistics = _newspaperStatisticsRepository.NewspaperStatistics();
            var newspaperProfiles = _newspaperService.GetAllNewspaperQualityProfiles();
            var profiles = _qualityProfileService.All().ToDictionary(p => p.Id);

            return seasonStatistics
                .GroupBy(s => s.NewspaperId)
                .Select(s =>
                {
                    var profileId = newspaperProfiles.GetValueOrDefault(s.Key);
                    profiles.TryGetValue(profileId, out var profile);
                    return MapNewspaperStatistics(s.ToList(), profile);
                })
                .ToList();
        }

        public NewspaperStatistics NewspaperStatistics(int newspaperId, int qualityProfileId)
        {
            var stats = _newspaperStatisticsRepository.NewspaperStatistics(newspaperId);

            if (stats == null || stats.Count == 0)
            {
                return new NewspaperStatistics();
            }

            var profile = _qualityProfileService.Get(qualityProfileId);

            return MapNewspaperStatistics(stats, profile);
        }

        private NewspaperStatistics MapNewspaperStatistics(List<SeasonStatistics> seasonStatistics, QualityProfile profile)
        {
            var newspaperStatistics = new NewspaperStatistics
            {
                SeasonStatistics = seasonStatistics,
                NewspaperId = seasonStatistics.First().NewspaperId,
                IssueFileCount = seasonStatistics.Sum(s => s.IssueFileCount),
                IssueCount = seasonStatistics.Sum(s => s.IssueCount),
                TotalIssueCount = seasonStatistics.Sum(s => s.TotalIssueCount),
                MonitoredIssueCount = seasonStatistics.Sum(s => s.MonitoredIssueCount),
                SizeOnDisk = seasonStatistics.Sum(s => s.SizeOnDisk),
                ReleaseGroups = seasonStatistics.SelectMany(s => s.ReleaseGroups).Distinct().ToList(),
                ReleaseTypes = seasonStatistics.SelectMany(s => s.ReleaseTypes).Distinct().OrderBy(s => s).ToList(),
                IssueFileQualities = SortQualities(seasonStatistics.SelectMany(s => s.IssueFileQualities).Distinct().ToList(), profile)
            };

            var nextAiring = seasonStatistics.Where(s => s.NextAiring != null).MinBy(s => s.NextAiring);
            var previousAiring = seasonStatistics.Where(s => s.PreviousAiring != null).MaxBy(s => s.PreviousAiring);
            var lastAired = seasonStatistics.Where(s => s.SeasonNumber > 0 && s.LastAired != null).MaxBy(s => s.LastAired);

            newspaperStatistics.NextAiring = nextAiring?.NextAiring;
            newspaperStatistics.PreviousAiring = previousAiring?.PreviousAiring;
            newspaperStatistics.LastAired = lastAired?.LastAired;

            return newspaperStatistics;
        }

        private static List<Quality> SortQualities(List<Quality> qualities, QualityProfile profile)
        {
            if (profile == null)
            {
                return qualities;
            }

            return qualities.OrderBy(q => profile.GetIndex(q.Id).Index).ToList();
        }
    }
}
