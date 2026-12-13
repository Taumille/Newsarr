using NzbDrone.Core.Organizer;

namespace Newsarr.Api.V3.Config
{
    public class NamingExampleResource
    {
        public string SingleIssueExample { get; set; }
        public string MultiIssueExample { get; set; }
        public string DailyIssueExample { get; set; }
        public string AnimeIssueExample { get; set; }
        public string AnimeMultiIssueExample { get; set; }
        public string NewspaperFolderExample { get; set; }
        public string SeasonFolderExample { get; set; }
        public string SpecialsFolderExample { get; set; }
    }

    public static class NamingConfigResourceMapper
    {
        public static NamingConfigResource ToResource(this NamingConfig model)
        {
            return new NamingConfigResource
            {
                Id = model.Id,

                RenameIssues = model.RenameIssues,
                ReplaceIllegalCharacters = model.ReplaceIllegalCharacters,
                ColonReplacementFormat = (int)model.ColonReplacementFormat,
                CustomColonReplacementFormat = model.CustomColonReplacementFormat,
                MultiIssueStyle = (int)model.MultiIssueStyle,
                StandardIssueFormat = model.StandardIssueFormat,
                DailyIssueFormat = model.DailyIssueFormat,
                AnimeIssueFormat = model.AnimeIssueFormat,
                NewspaperFolderFormat = model.NewspaperFolderFormat,
                SeasonFolderFormat = model.SeasonFolderFormat,
                SpecialsFolderFormat = model.SpecialsFolderFormat
            };
        }

        public static NamingConfig ToModel(this NamingConfigResource resource)
        {
            return new NamingConfig
            {
                Id = resource.Id,

                RenameIssues = resource.RenameIssues,
                ReplaceIllegalCharacters = resource.ReplaceIllegalCharacters,
                MultiIssueStyle = (MultiIssueStyle)resource.MultiIssueStyle,
                ColonReplacementFormat = (ColonReplacementFormat)resource.ColonReplacementFormat,
                CustomColonReplacementFormat = resource.CustomColonReplacementFormat ?? "",
                StandardIssueFormat = resource.StandardIssueFormat,
                DailyIssueFormat = resource.DailyIssueFormat,
                AnimeIssueFormat = resource.AnimeIssueFormat,
                NewspaperFolderFormat = resource.NewspaperFolderFormat,
                SeasonFolderFormat = resource.SeasonFolderFormat,
                SpecialsFolderFormat = resource.SpecialsFolderFormat
            };
        }
    }
}
