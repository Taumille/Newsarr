using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Releases;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class FullSeasonSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IReleaseProfileService _releaseProfileService;
        private readonly Logger _logger;

        public FullSeasonSpecification(IReleaseProfileService releaseProfileService, Logger logger)
        {
            _releaseProfileService = releaseProfileService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteIssue subject, ReleaseDecisionInformation information)
        {
            if (subject.ParsedIssueInfo.FullSeason && !AllowedWithoutAllIssuesAired(subject))
            {
                _logger.Debug("Checking if all issues in full season release have aired. {0}", subject.Release.Title);

                if (subject.Issues.Any(e => !e.AirDateUtc.HasValue || e.AirDateUtc.Value.After(DateTime.UtcNow.AddHours(24))))
                {
                    _logger.Debug("Full season release {0} rejected. All issues haven't aired yet.", subject.Release.Title);
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.FullSeasonNotAired, "Full season release rejected. All issues haven't aired yet.");
                }
            }

            return DownloadSpecDecision.Accept();
        }

        private bool AllowedWithoutAllIssuesAired(RemoteIssue subject)
        {
            var releaseProfiles = _releaseProfileService.EnabledForTags(subject.Newspaper.Tags, subject.Release.IndexerId);

            if (releaseProfiles.Empty())
            {
                return false;
            }

            // If multiple Release Profiles apply, the most restrictive one (i.e. the one that still
            // requires all issues to have aired) wins.
            var bestProfile = releaseProfiles.OrderBy(p => p.AllowSeasonPackWithoutAllIssuesAired).First();

            return bestProfile.AllowSeasonPackWithoutAllIssuesAired;
        }
    }
}
