using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine
{
    public interface IMakeDownloadDecision
    {
        List<DownloadDecision> GetRssDecision(List<ReleaseInfo> reports, bool pushedRelease = false);
        List<DownloadDecision> GetSearchDecision(List<ReleaseInfo> reports, SearchCriteriaBase searchCriteriaBase);
    }

    public class DownloadDecisionMaker : IMakeDownloadDecision
    {
        private readonly IEnumerable<IDownloadDecisionEngineSpecification> _specifications;
        private readonly IParsingService _parsingService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IRemoteIssueAggregationService _aggregationService;
        private readonly ISceneMappingService _sceneMappingService;
        private readonly Logger _logger;

        public DownloadDecisionMaker(IEnumerable<IDownloadDecisionEngineSpecification> specifications,
                                     IParsingService parsingService,
                                     ICustomFormatCalculationService formatService,
                                     IRemoteIssueAggregationService aggregationService,
                                     ISceneMappingService sceneMappingService,
                                     Logger logger)
        {
            _specifications = specifications;
            _parsingService = parsingService;
            _formatCalculator = formatService;
            _aggregationService = aggregationService;
            _sceneMappingService = sceneMappingService;
            _logger = logger;
        }

        public List<DownloadDecision> GetRssDecision(List<ReleaseInfo> reports, bool pushedRelease = false)
        {
            return GetDecisions(reports, pushedRelease).ToList();
        }

        public List<DownloadDecision> GetSearchDecision(List<ReleaseInfo> reports, SearchCriteriaBase searchCriteriaBase)
        {
            return GetDecisions(reports, false, searchCriteriaBase).ToList();
        }

        private IEnumerable<DownloadDecision> GetDecisions(List<ReleaseInfo> reports, bool pushedRelease, SearchCriteriaBase searchCriteria = null)
        {
            if (reports.Any())
            {
                _logger.ProgressInfo("Processing {0} releases", reports.Count);
            }
            else
            {
                _logger.ProgressInfo("No results found");
            }

            var reportNumber = 1;

            foreach (var report in reports)
            {
                DownloadDecision decision = null;
                ParsedIssueInfo parsedIssueInfo = null;
                _logger.ProgressTrace("Processing release {0}/{1}", reportNumber, reports.Count);
                _logger.Debug("Processing release '{0}' from '{1}'", report.Title, report.Indexer);

                try
                {
                    parsedIssueInfo = Parser.Parser.ParseTitle(report.Title);

                    if (parsedIssueInfo == null || parsedIssueInfo.IsPossibleSpecialIssue)
                    {
                        var specialIssueInfo = _parsingService.ParseSpecialIssueTitle(parsedIssueInfo, report.Title, report.TvdbId, report.TvRageId, report.ImdbId, report.TmdbId, searchCriteria);

                        if (specialIssueInfo != null)
                        {
                            parsedIssueInfo = specialIssueInfo;
                        }
                    }

                    if (parsedIssueInfo == null)
                    {
                        // Attempt to parse as a release that includes the season title without a season number
                        parsedIssueInfo = Parser.Parser.ParseSeasonTitle(report.Title);
                    }

                    if (parsedIssueInfo != null && !parsedIssueInfo.NewspaperTitle.IsNullOrWhiteSpace())
                    {
                        var remoteIssue = _parsingService.Map(parsedIssueInfo, report.TvdbId, report.TvRageId, report.ImdbId, report.TmdbId, searchCriteria);
                        remoteIssue.Release = report;
                        remoteIssue.ReleaseSource = GetReleaseSource(pushedRelease, searchCriteria);

                        if (remoteIssue.Newspaper == null)
                        {
                            var matchingTvdbId = _sceneMappingService.FindTvdbId(parsedIssueInfo.NewspaperTitle, parsedIssueInfo.ReleaseTitle, parsedIssueInfo.SeasonNumbers.FirstOrDefault(-1));

                            if (remoteIssue.AmbiguousNewspaper.IsAmbiguous())
                            {
                                decision = new DownloadDecision(remoteIssue, new DownloadRejection(DownloadRejectionReason.MultipleNewspaper, remoteIssue.AmbiguousNewspaper.ToAmbiguousNewspaperMessage()));
                            }
                            else if (matchingTvdbId.HasValue)
                            {
                                decision = new DownloadDecision(remoteIssue, new DownloadRejection(DownloadRejectionReason.MatchesAnotherNewspaper, $"{parsedIssueInfo.NewspaperTitle} matches an alias for newspaper with TVDB ID: {matchingTvdbId}"));
                            }
                            else
                            {
                                decision = new DownloadDecision(remoteIssue, new DownloadRejection(DownloadRejectionReason.UnknownNewspaper, "Unknown Newspaper"));
                            }
                        }
                        else if (remoteIssue.Issues.Empty())
                        {
                            decision = new DownloadDecision(remoteIssue, new DownloadRejection(DownloadRejectionReason.UnknownIssue, "Unable to identify correct issue(s) using release name and scene mappings"));
                        }
                        else
                        {
                            _aggregationService.Augment(remoteIssue);

                            remoteIssue.CustomFormats = _formatCalculator.ParseCustomFormat(remoteIssue, remoteIssue.Release.Size);
                            remoteIssue.CustomFormatScore = remoteIssue?.Newspaper?.QualityProfile?.Value.CalculateCustomFormatScore(remoteIssue.CustomFormats) ?? 0;

                            _logger.Trace("Custom Format Score of '{0}' [{1}] calculated for '{2}'", remoteIssue.CustomFormatScore, remoteIssue.CustomFormats?.ConcatToString(), report.Title);

                            remoteIssue.DownloadAllowed = remoteIssue.Issues.Any();
                            decision = GetDecisionForReport(remoteIssue, new ReleaseDecisionInformation(pushedRelease, searchCriteria));
                        }
                    }

                    if (searchCriteria != null)
                    {
                        if (parsedIssueInfo == null)
                        {
                            parsedIssueInfo = new ParsedIssueInfo
                            {
                                Languages = LanguageParser.ParseLanguages(report.Title),
                                Quality = QualityParser.ParseQuality(report.Title)
                            };
                        }

                        if (parsedIssueInfo.NewspaperTitle.IsNullOrWhiteSpace())
                        {
                            var remoteIssue = new RemoteIssue
                            {
                                Release = report,
                                ReleaseSource = GetReleaseSource(pushedRelease, searchCriteria),
                                ParsedIssueInfo = parsedIssueInfo,
                                Languages = parsedIssueInfo.Languages,
                            };

                            decision = new DownloadDecision(remoteIssue, new DownloadRejection(DownloadRejectionReason.UnableToParse, "Unable to parse release"));
                        }
                    }
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Couldn't process release.");

                    parsedIssueInfo ??= new ParsedIssueInfo
                    {
                        Languages = LanguageParser.ParseLanguages(report.Title),
                        Quality = QualityParser.ParseQuality(report.Title)
                    };

                    var remoteIssue = new RemoteIssue
                    {
                        Release = report,
                        ReleaseSource = GetReleaseSource(pushedRelease, searchCriteria),
                        ParsedIssueInfo = parsedIssueInfo,
                        Languages = parsedIssueInfo.Languages,
                    };

                    decision = new DownloadDecision(remoteIssue, new DownloadRejection(DownloadRejectionReason.Error, "Unexpected error processing release"));
                }

                reportNumber++;

                if (decision != null)
                {
                    if (decision.Rejections.Any())
                    {
                        _logger.Debug("Release '{0}' from '{1}' rejected for the following reasons: {2}", report.Title, report.Indexer, string.Join(", ", decision.Rejections));
                    }
                    else
                    {
                        _logger.Debug("Release '{0}' from '{1}' accepted", report.Title, report.Indexer);
                    }

                    yield return decision;
                }
            }
        }

        private DownloadDecision GetDecisionForReport(RemoteIssue remoteIssue, ReleaseDecisionInformation information)
        {
            var reasons = Array.Empty<DownloadRejection>();

            foreach (var specifications in _specifications.GroupBy(v => v.Priority).OrderBy(v => v.Key))
            {
                reasons = specifications.Select(c => EvaluateSpec(c, remoteIssue, information))
                                        .Where(c => c != null)
                                        .ToArray();

                if (reasons.Any())
                {
                    break;
                }
            }

            return new DownloadDecision(remoteIssue, reasons.ToArray());
        }

        private DownloadRejection EvaluateSpec(IDownloadDecisionEngineSpecification spec, RemoteIssue remoteIssue, ReleaseDecisionInformation information)
        {
            try
            {
                var result = spec.IsSatisfiedBy(remoteIssue, information);

                if (!result.Accepted)
                {
                    return new DownloadRejection(result.Reason, result.Message, spec.Type);
                }
            }
            catch (Exception e)
            {
                e.Data.Add("report", remoteIssue.Release.ToJson());
                e.Data.Add("parsed", remoteIssue.ParsedIssueInfo.ToJson());
                _logger.Error(e, "Couldn't evaluate decision on {0}", remoteIssue.Release.Title);
                return new DownloadRejection(DownloadRejectionReason.DecisionError, $"{spec.GetType().Name}: {e.Message}");
            }

            return null;
        }

        private ReleaseSourceType GetReleaseSource(bool pushedRelease, SearchCriteriaBase searchCriteria = null)
        {
            if (searchCriteria == null)
            {
                return pushedRelease ? ReleaseSourceType.ReleasePush : ReleaseSourceType.Rss;
            }

            if (searchCriteria.InteractiveSearch)
            {
                return ReleaseSourceType.InteractiveSearch;
            }
            else if (searchCriteria.UserInvokedSearch)
            {
                return ReleaseSourceType.UserInvokedSearch;
            }
            else
            {
                return ReleaseSourceType.Search;
            }
        }
    }
}
