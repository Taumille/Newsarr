using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace Newsarr.Api.V3.Parse
{
    public class ParsedIssueInfoResource
    {
        public string ReleaseTitle { get; set; }
        public string NewspaperTitle { get; set; }
        public NewspaperTitleInfo NewspaperTitleInfo { get; set; }
        public QualityModel Quality { get; set; }
        public List<int> SeasonNumbers { get; set; }
        public int SeasonNumber { get; set; }
        public int[] IssueNumbers { get; set; }
        public int[] AbsoluteIssueNumbers { get; set; }
        public decimal[] SpecialAbsoluteIssueNumbers { get; set; }
        public string AirDate { get; set; }
        public List<Language> Languages { get; set; }
        public bool FullSeason { get; set; }
        public bool IsPartialSeason { get; set; }
        public bool IsMultiSeason { get; set; }
        public bool IsSeasonExtra { get; set; }
        public bool IsSplitIssue { get; set; }
        public bool IsMiniNewspaper { get; set; }
        public bool Special { get; set; }
        public string ReleaseGroup { get; set; }
        public string ReleaseHash { get; set; }
        public int SeasonPart { get; set; }
        public string ReleaseTokens { get; set; }
        public int? DailyPart { get; set; }
        public bool IsDaily { get; set; }
        public bool IsAbsoluteNumbering { get; set; }
        public bool IsPossibleSpecialIssue { get; set; }
        public bool IsPossibleSceneSeasonSpecial { get; set; }
        public ReleaseType ReleaseType { get; set; }
    }

    public static class ParsedIssueInfoResourceMapper
    {
        public static ParsedIssueInfoResource ToResource(this ParsedIssueInfo model)
        {
            if (model == null)
            {
                return null;
            }

            return new ParsedIssueInfoResource
            {
                ReleaseTitle = model.ReleaseTitle,
                NewspaperTitle = model.NewspaperTitle,
                NewspaperTitleInfo = model.NewspaperTitleInfo,
                Quality = model.Quality,
                SeasonNumbers = model.SeasonNumbers,
                SeasonNumber = model.SeasonNumbers.FirstOrDefault(-1),
                IssueNumbers = model.IssueNumbers,
                AbsoluteIssueNumbers = model.AbsoluteIssueNumbers,
                SpecialAbsoluteIssueNumbers = model.SpecialAbsoluteIssueNumbers,
                AirDate = model.AirDate,
                Languages = model.Languages,
                FullSeason = model.FullSeason,
                IsPartialSeason = model.IsPartialSeason,
                IsMultiSeason = model.IsMultiSeason,
                IsSeasonExtra = model.IsSeasonExtra,
                IsSplitIssue = model.IsSplitIssue,
                IsMiniNewspaper = model.IsMiniNewspaper,
                Special = model.Special,
                ReleaseGroup = model.ReleaseGroup,
                ReleaseHash = model.ReleaseHash,
                SeasonPart = model.SeasonPart,
                ReleaseTokens = model.ReleaseTokens,
                DailyPart = model.DailyPart,
                IsDaily = model.IsDaily,
                IsAbsoluteNumbering = model.IsAbsoluteNumbering,
                IsPossibleSpecialIssue = model.IsPossibleSpecialIssue,
                IsPossibleSceneSeasonSpecial = model.IsPossibleSceneSeasonSpecial,
                ReleaseType = model.ReleaseType
            };
        }
    }
}
