using System.Linq;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators.Augmenters.Language
{
    public class AugmentLanguageFromFolder : IAugmentLanguage
    {
        public int Order => 2;
        public string Name => "FolderName";

        public AugmentLanguageResult AugmentLanguage(LocalIssue localIssue, DownloadClientItem downloadClientItem)
        {
            var languages = localIssue.FolderIssueInfo?.Languages;

            if (languages == null)
            {
                return null;
            }

            foreach (var issue in localIssue.Issues)
            {
                var issueTitleLanguage = LanguageParser.ParseLanguages(issue.Title);

                languages = languages.Except(issueTitleLanguage).ToList();
            }

            return new AugmentLanguageResult(languages, Confidence.Foldername);
        }
    }
}
