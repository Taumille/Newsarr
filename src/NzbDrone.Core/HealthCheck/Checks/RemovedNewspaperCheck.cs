using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.HealthCheck.Checks
{
    [CheckOn(typeof(NewspaperUpdatedEvent))]
    [CheckOn(typeof(NewspaperDeletedEvent))]
    [CheckOn(typeof(NewspaperRefreshCompleteEvent))]
    public class RemovedNewspaperCheck : HealthCheckBase, ICheckOnCondition<NewspaperUpdatedEvent>, ICheckOnCondition<NewspaperDeletedEvent>
    {
        private readonly INewspaperService _newspaperService;

        public RemovedNewspaperCheck(INewspaperService newspaperService, ILocalizationService localizationService)
            : base(localizationService)
        {
            _newspaperService = newspaperService;
        }

        public override HealthCheck Check()
        {
            var deletedNewspaper = _newspaperService.GetNewspaperByStatus(NewspaperStatusType.Deleted);

            if (deletedNewspaper.Empty())
            {
                return new HealthCheck(GetType());
            }

            var newspaperText = deletedNewspaper.Select(s => $"{s.Title} (tvdbid {s.TvdbId})").Join(", ");

            if (deletedNewspaper.Count == 1)
            {
                return new HealthCheck(GetType(),
                    HealthCheckResult.Error,
                    HealthCheckReason.RemovedNewspaperSingle,
                    _localizationService.GetLocalizedString("RemovedNewspaperSingleRemovedHealthCheckMessage", new Dictionary<string, object>
                    {
                        { "newspaper", newspaperText }
                    }),
                    "#newspaper-removed-from-thetvdb");
            }

            return new HealthCheck(GetType(),
                HealthCheckResult.Error,
                HealthCheckReason.RemovedNewspaperMultiple,
                _localizationService.GetLocalizedString("RemovedNewspaperMultipleRemovedHealthCheckMessage", new Dictionary<string, object>
                {
                    { "newspaper", newspaperText }
                }),
                "#newspaper-removed-from-thetvdb");
        }

        public bool ShouldCheckOnEvent(NewspaperDeletedEvent deletedEvent)
        {
            return deletedEvent.Newspaper.Any(s => s.Status == NewspaperStatusType.Deleted);
        }

        public bool ShouldCheckOnEvent(NewspaperUpdatedEvent updatedEvent)
        {
            return updatedEvent.Newspaper.Status == NewspaperStatusType.Deleted;
        }
    }
}
