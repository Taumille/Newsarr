using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.CustomFormats
{
    public class CustomFormatInput
    {
        public ParsedIssueInfo IssueInfo { get; set; }
        public Newspaper Newspaper { get; set; }
        public long Size { get; set; }
        public IndexerFlags IndexerFlags { get; set; }
        public List<Language> Languages { get; set; }
        public string Filename { get; set; }
        public ReleaseType ReleaseType { get; set; }

        public CustomFormatInput()
        {
            Languages = new List<Language>();
        }

        // public CustomFormatInput(ParsedIssueInfo issueInfo, Newspaper newspaper)
        // {
        //     IssueInfo = issueInfo;
        //     Newspaper = newspaper;
        // }
        //
        // public CustomFormatInput(ParsedIssueInfo issueInfo, Newspaper newspaper, long size, List<Language> languages)
        // {
        //     IssueInfo = issueInfo;
        //     Newspaper = newspaper;
        //     Size = size;
        //     Languages = languages;
        // }
        //
        // public CustomFormatInput(ParsedIssueInfo issueInfo, Newspaper newspaper, long size, List<Language> languages, string filename)
        // {
        //     IssueInfo = issueInfo;
        //     Newspaper = newspaper;
        //     Size = size;
        //     Languages = languages;
        //     Filename = filename;
        // }
    }
}
