using NzbDrone.Core.Notifications;

namespace Newsarr.Api.V3.Notifications
{
    public class NotificationResource : ProviderResource<NotificationResource>
    {
        public string Link { get; set; }
        public bool OnGrab { get; set; }
        public bool OnDownload { get; set; }
        public bool OnUpgrade { get; set; }
        public bool OnImportComplete { get; set; }
        public bool OnRename { get; set; }
        public bool OnNewspaperAdd { get; set; }
        public bool OnNewspaperDelete { get; set; }
        public bool OnIssueFileDelete { get; set; }
        public bool OnIssueFileDeleteForUpgrade { get; set; }
        public bool OnHealthIssue { get; set; }
        public bool IncludeHealthWarnings { get; set; }
        public bool OnHealthRestored { get; set; }
        public bool OnApplicationUpdate { get; set; }
        public bool OnManualInteractionRequired { get; set; }
        public bool SupportsOnGrab { get; set; }
        public bool SupportsOnDownload { get; set; }
        public bool SupportsOnUpgrade { get; set; }
        public bool SupportsOnImportComplete { get; set; }
        public bool SupportsOnRename { get; set; }
        public bool SupportsOnNewspaperAdd { get; set; }
        public bool SupportsOnNewspaperDelete { get; set; }
        public bool SupportsOnIssueFileDelete { get; set; }
        public bool SupportsOnIssueFileDeleteForUpgrade { get; set; }
        public bool SupportsOnHealthIssue { get; set; }
        public bool SupportsOnHealthRestored { get; set; }
        public bool SupportsOnApplicationUpdate { get; set; }
        public bool SupportsOnManualInteractionRequired { get; set; }
        public string TestCommand { get; set; }
    }

    public class NotificationResourceMapper : ProviderResourceMapper<NotificationResource, NotificationDefinition>
    {
        public override NotificationResource ToResource(NotificationDefinition definition)
        {
            if (definition == null)
            {
                return default(NotificationResource);
            }

            var resource = base.ToResource(definition);

            resource.OnGrab = definition.OnGrab;
            resource.OnDownload = definition.OnDownload;
            resource.OnUpgrade = definition.OnUpgrade;
            resource.OnImportComplete = definition.OnImportComplete;
            resource.OnRename = definition.OnRename;
            resource.OnNewspaperAdd = definition.OnNewspaperAdd;
            resource.OnNewspaperDelete = definition.OnNewspaperDelete;
            resource.OnIssueFileDelete = definition.OnIssueFileDelete;
            resource.OnIssueFileDeleteForUpgrade = definition.OnIssueFileDeleteForUpgrade;
            resource.OnHealthIssue = definition.OnHealthIssue;
            resource.IncludeHealthWarnings = definition.IncludeHealthWarnings;
            resource.OnHealthRestored = definition.OnHealthRestored;
            resource.OnApplicationUpdate = definition.OnApplicationUpdate;
            resource.OnManualInteractionRequired = definition.OnManualInteractionRequired;
            resource.SupportsOnGrab = definition.SupportsOnGrab;
            resource.SupportsOnDownload = definition.SupportsOnDownload;
            resource.SupportsOnUpgrade = definition.SupportsOnUpgrade;
            resource.SupportsOnImportComplete = definition.SupportsOnImportComplete;
            resource.SupportsOnRename = definition.SupportsOnRename;
            resource.SupportsOnNewspaperAdd = definition.SupportsOnNewspaperAdd;
            resource.SupportsOnNewspaperDelete = definition.SupportsOnNewspaperDelete;
            resource.SupportsOnIssueFileDelete = definition.SupportsOnIssueFileDelete;
            resource.SupportsOnIssueFileDeleteForUpgrade = definition.SupportsOnIssueFileDeleteForUpgrade;
            resource.SupportsOnHealthIssue = definition.SupportsOnHealthIssue;
            resource.SupportsOnHealthRestored = definition.SupportsOnHealthRestored;
            resource.SupportsOnApplicationUpdate = definition.SupportsOnApplicationUpdate;
            resource.SupportsOnManualInteractionRequired = definition.SupportsOnManualInteractionRequired;

            return resource;
        }

        public override NotificationDefinition ToModel(NotificationResource resource, NotificationDefinition existingDefinition)
        {
            if (resource == null)
            {
                return default(NotificationDefinition);
            }

            var definition = base.ToModel(resource, existingDefinition);

            definition.OnGrab = resource.OnGrab;
            definition.OnDownload = resource.OnDownload;
            definition.OnUpgrade = resource.OnUpgrade;
            definition.OnImportComplete = resource.OnImportComplete;
            definition.OnRename = resource.OnRename;
            definition.OnNewspaperAdd = resource.OnNewspaperAdd;
            definition.OnNewspaperDelete = resource.OnNewspaperDelete;
            definition.OnIssueFileDelete = resource.OnIssueFileDelete;
            definition.OnIssueFileDeleteForUpgrade = resource.OnIssueFileDeleteForUpgrade;
            definition.OnHealthIssue = resource.OnHealthIssue;
            definition.IncludeHealthWarnings = resource.IncludeHealthWarnings;
            definition.OnHealthRestored = resource.OnHealthRestored;
            definition.OnApplicationUpdate = resource.OnApplicationUpdate;
            definition.OnManualInteractionRequired = resource.OnManualInteractionRequired;
            definition.SupportsOnGrab = resource.SupportsOnGrab;
            definition.SupportsOnDownload = resource.SupportsOnDownload;
            definition.SupportsOnUpgrade = resource.SupportsOnUpgrade;
            definition.SupportsOnImportComplete = resource.SupportsOnImportComplete;
            definition.SupportsOnRename = resource.SupportsOnRename;
            definition.SupportsOnNewspaperAdd = resource.SupportsOnNewspaperAdd;
            definition.SupportsOnNewspaperDelete = resource.SupportsOnNewspaperDelete;
            definition.SupportsOnIssueFileDelete = resource.SupportsOnIssueFileDelete;
            definition.SupportsOnIssueFileDeleteForUpgrade = resource.SupportsOnIssueFileDeleteForUpgrade;
            definition.SupportsOnHealthIssue = resource.SupportsOnHealthIssue;
            definition.SupportsOnHealthRestored = resource.SupportsOnHealthRestored;
            definition.SupportsOnApplicationUpdate = resource.SupportsOnApplicationUpdate;
            definition.SupportsOnManualInteractionRequired = resource.SupportsOnManualInteractionRequired;

            return definition;
        }
    }
}
