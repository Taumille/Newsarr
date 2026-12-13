using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class AcceptableSizeSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IIssueService _issueService;
        private readonly Logger _logger;

        public AcceptableSizeSpecification(IIssueService issueService, Logger logger)
        {
            _issueService = issueService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteIssue subject, ReleaseDecisionInformation information)
        {
            _logger.Debug("Beginning size check for: {0}", subject);

            var quality = subject.ParsedIssueInfo.Quality.Quality;

            if (subject.ParsedIssueInfo.Special)
            {
                _logger.Debug("Special release found, skipping size check.");
                return DownloadSpecDecision.Accept();
            }

            if (subject.Release.Size == 0)
            {
                _logger.Debug("Release has unknown size, skipping size check");
                return DownloadSpecDecision.Accept();
            }

            var newspaperRuntime = subject.Newspaper.Runtime;
            var runtime = 0;

            if (newspaperRuntime == 0)
            {
                var firstSeasonNumber = subject.Newspaper.Seasons.Where(s => s.SeasonNumber > 0).Min(s => s.SeasonNumber);
                var pilotIssue = _issueService.GetIssuesBySeason(subject.Newspaper.Id, firstSeasonNumber).First();

                if (subject.Issues.First().SeasonNumber == pilotIssue.SeasonNumber)
                {
                    // If the first issue has an air date use it, otherwise use the release's publish date because like runtime it may not have updated yet.
                    var gracePeriodEnd = (pilotIssue.AirDateUtc ?? subject.Release.PublishDate).AddHours(24);

                    // If issues don't have an air date that is okay, otherwise make sure it's within 24 hours of the first issue airing.
                    if (subject.Issues.All(e => !e.AirDateUtc.HasValue || e.AirDateUtc.Value.Before(gracePeriodEnd)))
                    {
                        _logger.Debug("Newspaper runtime is 0, but all issues in release aired within 24 hours of first issue in season, defaulting runtime to 45 minutes");
                        newspaperRuntime = 45;
                    }
                }
            }

            // For each issue use the runtime of the issue or fallback to the newspaper runtime
            // (which in turn might have fallen back to a default runtime of 45)
            foreach (var issue in subject.Issues)
            {
                runtime += issue.Runtime > 0 ? issue.Runtime : newspaperRuntime;
            }

            // Reject if the run time is 0
            if (runtime == 0)
            {
                _logger.Debug("Runtime of all issues is 0, unable to validate size until it is available, rejecting");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.UnknownRuntime, "Runtime of all issues is 0, unable to validate size until it is available");
            }

            var qualityProfile = subject.Newspaper.QualityProfile.Value;
            var qualityIndex = qualityProfile.GetIndex(quality, true);
            var qualityOrGroup = qualityProfile.Items[qualityIndex.Index];
            var item = qualityOrGroup.Quality == null ? qualityOrGroup.Items[qualityIndex.GroupIndex] : qualityOrGroup;

            if (item.MinSize.HasValue)
            {
                var minSize = item.MinSize.Value.Megabytes();

                // Multiply maxSize by runtime of all issues
                minSize *= runtime;

                // If the parsed size is smaller than minSize we don't want it
                if (subject.Release.Size < minSize)
                {
                    var runtimeMessage = subject.Issues.Count == 1 ? $"{runtime}min" : $"{subject.Issues.Count} issues totalling {runtime}min";

                    _logger.Debug("Item: {0}, Size: {1} is smaller than minimum allowed size ({2} bytes for {3}), rejecting.", subject, subject.Release.Size, minSize, runtimeMessage);
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.BelowMinimumSize, "{0} is smaller than minimum allowed {1} (for {2})", subject.Release.Size.SizeSuffix(), minSize.SizeSuffix(), runtimeMessage);
                }
            }

            if (!item.MaxSize.HasValue || item.MaxSize.Value == 0)
            {
                _logger.Debug("Max size is unlimited, skipping size check");
            }
            else
            {
                var maxSize = item.MaxSize.Value.Megabytes();

                // Multiply maxSize by runtime of all issues
                maxSize *= runtime;

                // If the parsed size is greater than maxSize we don't want it
                if (subject.Release.Size > maxSize)
                {
                    var runtimeMessage = subject.Issues.Count == 1 ? $"{runtime}min" : $"{subject.Issues.Count} issues totalling {runtime}min";

                    _logger.Debug("Item: {0}, Size: {1} is greater than maximum allowed size ({2} for {3}), rejecting", subject, subject.Release.Size, maxSize, runtimeMessage);
                    return DownloadSpecDecision.Reject(DownloadRejectionReason.AboveMaximumSize, "{0} is larger than maximum allowed {1} (for {2})", subject.Release.Size.SizeSuffix(), maxSize.SizeSuffix(), runtimeMessage);
                }
            }

            _logger.Debug("Item: {0}, meets size constraints", subject);
            return DownloadSpecDecision.Accept();
        }
    }
}
