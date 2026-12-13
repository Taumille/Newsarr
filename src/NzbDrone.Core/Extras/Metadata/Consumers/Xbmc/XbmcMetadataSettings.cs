using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Xbmc
{
    public class XbmcSettingsValidator : AbstractValidator<XbmcMetadataSettings>
    {
    }

    public class XbmcMetadataSettings : IProviderConfig
    {
        private static readonly XbmcSettingsValidator Validator = new XbmcSettingsValidator();

        public XbmcMetadataSettings()
        {
            NewspaperMetadata = true;
            NewspaperMetadataIssueGuide = false;
            NewspaperMetadataUrl = false;
            IssueMetadata = true;
            NewspaperImages = true;
            SeasonImages = true;
            IssueImages = true;
        }

        [FieldDefinition(0, Label = "MetadataSettingsNewspaperMetadata", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "MetadataXmbcSettingsNewspaperMetadataHelpText")]
        public bool NewspaperMetadata { get; set; }

        [FieldDefinition(1, Label = "MetadataSettingsNewspaperMetadataIssueGuide", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "MetadataXmbcSettingsNewspaperMetadataIssueGuideHelpText")]
        public bool NewspaperMetadataIssueGuide { get; set; }

        [FieldDefinition(2, Label = "MetadataSettingsNewspaperMetadataUrl", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "MetadataXmbcSettingsNewspaperMetadataUrlHelpText")]
        public bool NewspaperMetadataUrl { get; set; }

        [FieldDefinition(3, Label = "MetadataSettingsIssueMetadata", Type = FieldType.Checkbox, Section = MetadataSectionType.Metadata, HelpText = "<filename>.nfo")]
        public bool IssueMetadata { get; set; }

        [FieldDefinition(4, Label = "MetadataSettingsIssueMetadataImageThumbs", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "MetadataXmbcSettingsIssueMetadataImageThumbsHelpText")]
        public bool IssueImageThumb { get; set; }

        [FieldDefinition(5, Label = "MetadataSettingsNewspaperImages", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "fanart.jpg, poster.jpg, banner.jpg")]
        public bool NewspaperImages { get; set; }

        [FieldDefinition(6, Label = "MetadataSettingsSeasonImages", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "season##-poster.jpg, season##-banner.jpg, season-specials-poster.jpg, season-specials-banner.jpg")]
        public bool SeasonImages { get; set; }

        [FieldDefinition(7, Label = "MetadataSettingsIssueImages", Type = FieldType.Checkbox, Section = MetadataSectionType.Image, HelpText = "<filename>-thumb.jpg")]
        public bool IssueImages { get; set; }

        public bool IsValid => true;

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
