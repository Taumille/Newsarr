using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.NewspaperStats;

namespace Newsarr.Api.V3.Newspaper
{
    public class NewspaperStatisticsResource
    {
        public int SeasonCount { get; set; }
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

    public static class NewspaperStatisticsResourceMapper
    {
        public static NewspaperStatisticsResource ToResource(this NewspaperStatistics model, List<SeasonResource> seasons)
        {
            if (model == null)
            {
                return null;
            }

            return new NewspaperStatisticsResource
            {
                SeasonCount = seasons == null ? 0 : seasons.Where(s => s.SeasonNumber > 0).Count(),
                IssueFileCount = model.IssueFileCount,
                IssueCount = model.IssueCount,
                TotalIssueCount = model.TotalIssueCount,
                SizeOnDisk = model.SizeOnDisk,
                ReleaseGroups = model.ReleaseGroups
            };
        }
    }
}
