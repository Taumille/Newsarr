using System;
using System.Collections.Generic;
using NzbDrone.Core.NewspaperStats;

namespace Newsarr.Api.V3.Newspaper
{
    public class SeasonStatisticsResource
    {
        public DateTime? NextAiring { get; set; }
        public DateTime? PreviousAiring { get; set; }
        public int IssueFileCount { get; set; }
        public int IssueCount { get; set; }
        public int TotalIssueCount { get; set; }
        public long SizeOnDisk { get; set; }
        public List<string> ReleaseGroups { get; set; }

        public decimal PercentOfIssues
        {
            get
            {
                if (IssueCount == 0)
                {
                    return 0;
                }

                return (decimal)IssueFileCount / (decimal)IssueCount * 100;
            }
        }
    }

    public static class SeasonStatisticsResourceMapper
    {
        public static SeasonStatisticsResource ToResource(this SeasonStatistics model)
        {
            if (model == null)
            {
                return null;
            }

            return new SeasonStatisticsResource
            {
                NextAiring = model.NextAiring,
                PreviousAiring = model.PreviousAiring,
                IssueFileCount = model.IssueFileCount,
                IssueCount = model.IssueCount,
                TotalIssueCount = model.TotalIssueCount,
                SizeOnDisk = model.SizeOnDisk,
                ReleaseGroups = model.ReleaseGroups
            };
        }
    }
}
