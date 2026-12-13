using System.Collections.Generic;
using System.Linq;
using Newsarr.Http.REST;

namespace Newsarr.Api.V3.Issues
{
    public class RenameIssueResource : RestResource
    {
        public int NewspaperId { get; set; }
        public int SeasonNumber { get; set; }
        public List<int> IssueNumbers { get; set; }
        public int IssueFileId { get; set; }
        public string ExistingPath { get; set; }
        public string NewPath { get; set; }
    }

    public static class RenameIssueResourceMapper
    {
        public static RenameIssueResource ToResource(this NzbDrone.Core.MediaFiles.RenameIssueFilePreview model)
        {
            if (model == null)
            {
                return null;
            }

            return new RenameIssueResource
            {
                Id = model.IssueFileId,
                NewspaperId = model.NewspaperId,
                SeasonNumber = model.SeasonNumber,
                IssueNumbers = model.IssueNumbers.ToList(),
                IssueFileId = model.IssueFileId,
                ExistingPath = model.ExistingPath,
                NewPath = model.NewPath
            };
        }

        public static List<RenameIssueResource> ToResource(this IEnumerable<NzbDrone.Core.MediaFiles.RenameIssueFilePreview> models)
        {
            return models.Select(ToResource).ToList();
        }
    }
}
