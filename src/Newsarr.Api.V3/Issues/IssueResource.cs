using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Newsarr.Api.V3.IssueFiles;
using Newsarr.Api.V3.Newspaper;
using Newsarr.Http.REST;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Tv;
using Swashbuckle.AspNetCore.Annotations;

namespace Newsarr.Api.V3.Issues
{
    public class IssueResource : RestResource
    {
        public int NewspaperId { get; set; }
        public int TvdbId { get; set; }
        public int IssueFileId { get; set; }
        public int SeasonNumber { get; set; }
        public int IssueNumber { get; set; }
        public string Title { get; set; }
        public string AirDate { get; set; }
        public DateTime? AirDateUtc { get; set; }
        public DateTime? LastSearchTime { get; set; }
        public int Runtime { get; set; }
        public string FinaleType { get; set; }
        public string Overview { get; set; }
        public IssueFileResource IssueFile { get; set; }
        public bool HasFile { get; set; }
        public bool Monitored { get; set; }
        public int? AbsoluteIssueNumber { get; set; }
        public int? SceneAbsoluteIssueNumber { get; set; }
        public int? SceneIssueNumber { get; set; }
        public int? SceneSeasonNumber { get; set; }
        public bool UnverifiedSceneNumbering { get; set; }
        public NewspaperResource Newspaper { get; set; }
        public List<MediaCover> Images { get; set; }

        // Hiding this so people don't think its usable (only used to set the initial state)
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [SwaggerIgnore]
        public bool Grabbed { get; set; }
    }

    public static class IssueResourceMapper
    {
        public static IssueResource ToResource(this Issue model)
        {
            if (model == null)
            {
                return null;
            }

            return new IssueResource
            {
                Id = model.Id,

                NewspaperId = model.NewspaperId,
                TvdbId = model.TvdbId,
                IssueFileId = model.IssueFileId,
                SeasonNumber = model.SeasonNumber,
                IssueNumber = model.IssueNumber,
                Title = model.Title,
                AirDate = model.AirDate,
                AirDateUtc = model.AirDateUtc,
                Runtime = model.Runtime,
                FinaleType = model.FinaleType,
                Overview = model.Overview,
                LastSearchTime = model.LastSearchTime,

                // IssueFile

                HasFile = model.HasFile,
                Monitored = model.Monitored,
                AbsoluteIssueNumber = model.AbsoluteIssueNumber,
                SceneAbsoluteIssueNumber = model.SceneAbsoluteIssueNumber,
                SceneIssueNumber = model.SceneIssueNumber,
                SceneSeasonNumber = model.SceneSeasonNumber,
                UnverifiedSceneNumbering = model.UnverifiedSceneNumbering,

                // Newspaper = model.Newspaper.MapToResource(),
            };
        }

        public static List<IssueResource> ToResource(this IEnumerable<Issue> models)
        {
            if (models == null)
            {
                return null;
            }

            return models.Select(ToResource).ToList();
        }
    }
}
