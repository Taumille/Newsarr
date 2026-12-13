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
        public int[] IssueNumbers { get; set; }
        public int[] AbsoluteIssueNumbers { get; set; }
        public decimal[] SpecialAbsoluteIssueNumbers { get; set; }
        public string AirDate { get; set; }
        public List<Language> Languages { get; set; }
        public bool IsSplitIssue { get; set; }
        public bool IsMiniNewspaper { get; set; }
        public bool Special { get; set; }
        public string ReleaseGroup { get; set; }
        public string ReleaseHash { get; set; }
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
                       IssueNumbers.Length == 0) || (!NewspaperTitle.IsNullOrWhiteSpace() && Special)) ||
                       (IssueNumbers.Length == 1 && IssueNumbers[0] == 0);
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
            else if (IssueNumbers != null && IssueNumbers.Any())
            {
                issueString = string.Format("E{0}", string.Join("-", IssueNumbers.Select(c => c.ToString("00"))));
            }
            else if (AbsoluteIssueNumbers != null && AbsoluteIssueNumbers.Any())
            {
                issueString = string.Format("{0}", string.Join("-", AbsoluteIssueNumbers.Select(c => c.ToString("000"))));
            }
            else if (Special)
            {
                issueString = "[Unknown Special]";
            }

            return string.Format("{0} - {1} {2}", NewspaperTitle, issueString, Quality);
        }
    }
}
