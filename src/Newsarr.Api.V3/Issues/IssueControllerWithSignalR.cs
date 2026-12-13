using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Newsarr.Api.V3.IssueFiles;
using Newsarr.Api.V3.Newspaper;
using Newsarr.Http.REST;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore.Events;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv;
using NzbDrone.SignalR;

namespace Newsarr.Api.V3.Issues
{
    public abstract class IssueControllerWithSignalR : RestControllerWithSignalR<IssueResource, Issue>,
                                                         IHandle<IssueGrabbedEvent>,
                                                         IHandle<IssueImportedEvent>,
                                                         IHandle<IssueFileDeletedEvent>
    {
        protected readonly IIssueService _issueService;
        protected readonly INewspaperService _newspaperService;
        protected readonly IUpgradableSpecification _upgradableSpecification;
        protected readonly ICustomFormatCalculationService _formatCalculator;

        protected IssueControllerWithSignalR(IIssueService issueService,
                                           INewspaperService newspaperService,
                                           IUpgradableSpecification upgradableSpecification,
                                           ICustomFormatCalculationService formatCalculator,
                                           IBroadcastSignalRMessage signalRBroadcaster)
            : base(signalRBroadcaster)
        {
            _issueService = issueService;
            _newspaperService = newspaperService;
            _upgradableSpecification = upgradableSpecification;
            _formatCalculator = formatCalculator;
        }

        protected IssueControllerWithSignalR(IIssueService issueService,
                                           INewspaperService newspaperService,
                                           IUpgradableSpecification upgradableSpecification,
                                           ICustomFormatCalculationService formatCalculator,
                                           IBroadcastSignalRMessage signalRBroadcaster,
                                           string resource)
            : base(signalRBroadcaster)
        {
            _issueService = issueService;
            _newspaperService = newspaperService;
            _upgradableSpecification = upgradableSpecification;
            _formatCalculator = formatCalculator;
        }

        protected override IssueResource GetResourceById(int id)
        {
            var issue = _issueService.GetIssue(id);
            var resource = MapToResource(issue, true, true, true);
            return resource;
        }

        protected IssueResource MapToResource(Issue issue, bool includeNewspaper, bool includeIssueFile, bool includeImages)
        {
            var resource = issue.ToResource();

            if (includeNewspaper || includeIssueFile || includeImages)
            {
                var newspaper = issue.Newspaper ?? _newspaperService.GetNewspaper(issue.NewspaperId);

                if (includeNewspaper)
                {
                    resource.Newspaper = newspaper.ToResource();
                }

                if (includeIssueFile && issue.IssueFileId != 0)
                {
                    resource.IssueFile = issue.IssueFile.Value.ToResource(newspaper, _upgradableSpecification, _formatCalculator);
                }

                if (includeImages)
                {
                    resource.Images = issue.Images;
                }
            }

            return resource;
        }

        protected List<IssueResource> MapToResource(List<Issue> issues, bool includeNewspaper, bool includeIssueFile, bool includeImages)
        {
            var result = issues.ToResource();

            if (includeNewspaper || includeIssueFile || includeImages)
            {
                var newspaperDict = new Dictionary<int, NzbDrone.Core.Tv.Newspaper>();
                for (var i = 0; i < issues.Count; i++)
                {
                    var issue = issues[i];
                    var resource = result[i];

                    var newspaper = issue.Newspaper ?? newspaperDict.GetValueOrDefault(issues[i].NewspaperId) ?? _newspaperService.GetNewspaper(issues[i].NewspaperId);
                    newspaperDict[newspaper.Id] = newspaper;

                    if (includeNewspaper)
                    {
                        resource.Newspaper = newspaper.ToResource();
                    }

                    if (includeIssueFile && issue.IssueFileId != 0)
                    {
                        resource.IssueFile = issue.IssueFile.Value.ToResource(newspaper, _upgradableSpecification, _formatCalculator);
                    }

                    if (includeImages)
                    {
                        resource.Images = issue.Images;
                    }
                }
            }

            return result;
        }

        [NonAction]
        public void Handle(IssueGrabbedEvent message)
        {
            foreach (var issue in message.Issue.Issues)
            {
                var resource = issue.ToResource();
                resource.Grabbed = true;

                BroadcastResourceChange(ModelAction.Updated, resource);
            }
        }

        [NonAction]
        public void Handle(IssueImportedEvent message)
        {
            foreach (var issue in message.IssueInfo.Issues)
            {
                BroadcastResourceChange(ModelAction.Updated, issue.Id);
            }
        }

        [NonAction]
        public void Handle(IssueFileDeletedEvent message)
        {
            foreach (var issue in message.IssueFile.Issues.Value)
            {
                BroadcastResourceChange(ModelAction.Updated, issue.Id);
            }
        }
    }
}
