using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Parser.Model
{
    public class ParsedIssueInfo
    {
        public string ReleaseTitle { get; set; }
        public string NewspaperTitle { get; set; }
        public NewspaperTitleInfo NewspaperTitleInfo { get; set; }
        public QualityModel Quality { get; set; }
        public List<int> SeasonNumbers { get; set; } = [];
        public int[] IssueNumbers { get; set; }
        public int[] AbsoluteIssueNumbers { get; set; }
        public decimal[] SpecialAbsoluteIssueNumbers { get; set; }
        public string AirDate { get; set; }
        public List<Language> Languages { get; set; }
        public bool FullSeason { get; set; }
        public bool IsPartialSeason { get; set; }
        public bool IsMultiSeason => SeasonNumbers.Count > 1;
        public bool IsSeasonExtra { get; set; }
        public bool IsSeasonTitle { get; set; }
        public bool IsSplitIssue { get; set; }
        public bool IsMiniNewspaper { get; set; }
        public bool Special { get; set; }
        public string ReleaseGroup { get; set; }
        public string ReleaseHash { get; set; }
        public int SeasonPart { get; set; }
        public string ReleaseTokens { get; set; }
        public int? DailyPart { get; set; }

        public ParsedIssueInfo()
        {
            IssueNumbers = Array.Empty<int>();
            AbsoluteIssueNumbers = Array.Empty<int>();
            SpecialAbsoluteIssueNumbers = Array.Empty<decimal>();
            Languages = new List<Language>();
        }

        public bool IsDaily
        {
            get
            {
                return !string.IsNullOrWhiteSpace(AirDate);
            }

            private set
            {
            }
        }

        public bool IsAbsoluteNumbering
        {
            get
            {
                return AbsoluteIssueNumbers.Any();
            }

            private set
            {
            }
        }

        public bool IsPossibleSpecialIssue
        {
            get
            {
                return ((AirDate.IsNullOrWhiteSpace() &&
                       NewspaperTitle.IsNullOrWhiteSpace() &&
                       (IssueNumbers.Length == 0 || SeasonNumbers.FirstOrDefault(-1) == 0)) || (!NewspaperTitle.IsNullOrWhiteSpace() && Special)) ||
                       (IssueNumbers.Length == 1 && IssueNumbers[0] == 0);
            }

            private set
            {
            }
        }

        public bool IsPossibleSceneSeasonSpecial
        {
            get
            {
                return SeasonNumbers.FirstOrDefault() != 0 && IssueNumbers.Length == 1 && IssueNumbers[0] == 0;
            }

            private set
            {
            }
        }

        public ReleaseType ReleaseType
        {
            get
            {
                if (IssueNumbers.Length > 1 || AbsoluteIssueNumbers.Length > 1)
                {
                    return Model.ReleaseType.MultiIssue;
                }

                if (IssueNumbers.Length == 1 || AbsoluteIssueNumbers.Length == 1)
                {
                    return Model.ReleaseType.SingleIssue;
                }

                if (FullSeason)
                {
                    return IsMultiSeason ? Model.ReleaseType.MultiSeasonPack : Model.ReleaseType.SeasonPack;
                }

                return Model.ReleaseType.Unknown;
            }
        }

        public override string ToString()
        {
            var issueString = "[Unknown Issue]";

            if (IsDaily && IssueNumbers.Empty())
            {
                issueString = string.Format("{0}", AirDate);
            }
            else if (FullSeason)
            {
                issueString = SeasonNumbers.Any() ? SeasonNumbersFormatter.Format(SeasonNumbers, "00") : "[Unknown Season]";
            }
            else if (IssueNumbers != null && IssueNumbers.Any())
            {
                issueString = string.Format("S{0:00}E{1}", SeasonNumbers.FirstOrDefault(), string.Join("-", IssueNumbers.Select(c => c.ToString("00"))));
            }
            else if (AbsoluteIssueNumbers != null && AbsoluteIssueNumbers.Any())
            {
                issueString = string.Format("{0}", string.Join("-", AbsoluteIssueNumbers.Select(c => c.ToString("000"))));
            }
            else if (Special)
            {
                if (SeasonNumbers.FirstOrDefault() != 0)
                {
                    issueString = string.Format("[Unknown Season {0:00} Special]", SeasonNumbers.First());
                }
                else
                {
                    issueString = "[Unknown Special]";
                }
            }

            return string.Format("{0} - {1} {2}", NewspaperTitle, issueString, Quality);
        }
    }
}
