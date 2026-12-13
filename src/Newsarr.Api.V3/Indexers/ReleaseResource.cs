using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Newsarr.Api.V3.CustomFormats;
using Newsarr.Api.V3.Newspaper;
using Newsarr.Http.REST;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace Newsarr.Api.V3.Indexers
{
    public class ReleaseResource : RestResource
    {
        public string Guid { get; set; }
        public QualityModel Quality { get; set; }
        public int QualityWeight { get; set; }
        public int Age { get; set; }
        public double AgeHours { get; set; }
        public double AgeMinutes { get; set; }
        public long Size { get; set; }
        public int IndexerId { get; set; }
        public string Indexer { get; set; }
        public string ReleaseGroup { get; set; }
        public string SubGroup { get; set; }
        public string ReleaseHash { get; set; }
        public string Title { get; set; }
        public bool FullSeason { get; set; }
        public bool SceneSource { get; set; }
        public int SeasonNumber { get; set; }
        public List<int> SeasonNumbers { get; set; }
        public List<Language> Languages { get; set; }
        public int LanguageWeight { get; set; }
        public string AirDate { get; set; }
        public string NewspaperTitle { get; set; }
        public int[] IssueNumbers { get; set; }
        public int[] AbsoluteIssueNumbers { get; set; }
        public int? MappedSeasonNumber { get; set; }
        public int[] MappedIssueNumbers { get; set; }
        public int[] MappedAbsoluteIssueNumbers { get; set; }
        public int? MappedNewspaperId { get; set; }
        public IEnumerable<ReleaseIssueResource> MappedIssueInfo { get; set; }
        public bool Approved { get; set; }
        public bool TemporarilyRejected { get; set; }
        public bool Rejected { get; set; }
        public int TvdbId { get; set; }
        public int TvRageId { get; set; }
        public string ImdbId { get; set; }
        public int TmdbId { get; set; }
        public IEnumerable<string> Rejections { get; set; }
        public DateTime PublishDate { get; set; }
        public string CommentUrl { get; set; }
        public string DownloadUrl { get; set; }
        public string InfoUrl { get; set; }
        public bool IssueRequested { get; set; }
        public bool DownloadAllowed { get; set; }
        public int ReleaseWeight { get; set; }
        public List<CustomFormatResource> CustomFormats { get; set; }
        public int CustomFormatScore { get; set; }
        public AlternateTitleResource SceneMapping { get; set; }

        public string MagnetUrl { get; set; }
        public string InfoHash { get; set; }
        public int? Seeders { get; set; }
        public int? Leechers { get; set; }
        public DownloadProtocol Protocol { get; set; }
        public int IndexerFlags { get; set; }

        public bool IsDaily { get; set; }
        public bool IsAbsoluteNumbering { get; set; }
        public bool IsPossibleSpecialIssue { get; set; }
        public bool Special { get; set; }

        // Sent when queuing an unknown release

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int? NewspaperId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int? IssueId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public List<int> IssueIds { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int? DownloadClientId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public string DownloadClient { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool? ShouldOverride { get; set; }
    }

    public static class ReleaseResourceMapper
    {
        public static ReleaseResource ToResource(this DownloadDecision model)
        {
            var releaseInfo = model.RemoteIssue.Release;
            var parsedIssueInfo = model.RemoteIssue.ParsedIssueInfo;
            var remoteIssue = model.RemoteIssue;
            var torrentInfo = (model.RemoteIssue.Release as TorrentInfo) ?? new TorrentInfo();
            var indexerFlags = torrentInfo.IndexerFlags;

            return new ReleaseResource
            {
                Guid = releaseInfo.Guid,
                Quality = parsedIssueInfo.Quality,

                // QualityWeight
                Age = releaseInfo.Age,
                AgeHours = releaseInfo.AgeHours,
                AgeMinutes = releaseInfo.AgeMinutes,
                Size = releaseInfo.Size,
                IndexerId = releaseInfo.IndexerId,
                Indexer = releaseInfo.Indexer,
                ReleaseGroup = parsedIssueInfo.ReleaseGroup,
                ReleaseHash = parsedIssueInfo.ReleaseHash,
                Title = releaseInfo.Title,
                FullSeason = parsedIssueInfo.FullSeason,
                SeasonNumber = parsedIssueInfo.SeasonNumbers.FirstOrDefault(-1),
                SeasonNumbers = parsedIssueInfo.SeasonNumbers,
                Languages = remoteIssue.Languages,
                AirDate = parsedIssueInfo.AirDate,
                NewspaperTitle = parsedIssueInfo.NewspaperTitle,
                IssueNumbers = parsedIssueInfo.IssueNumbers,
                AbsoluteIssueNumbers = parsedIssueInfo.AbsoluteIssueNumbers,
                MappedNewspaperId = remoteIssue.Newspaper?.Id,
                MappedSeasonNumber = remoteIssue.Issues.FirstOrDefault()?.SeasonNumber,
                MappedIssueNumbers = remoteIssue.Issues.Select(v => v.IssueNumber).ToArray(),
                MappedAbsoluteIssueNumbers = remoteIssue.Issues.Where(v => v.AbsoluteIssueNumber.HasValue).Select(v => v.AbsoluteIssueNumber.Value).ToArray(),
                MappedIssueInfo = remoteIssue.Issues.Select(v => new ReleaseIssueResource(v)),
                Approved = model.Approved,
                TemporarilyRejected = model.TemporarilyRejected,
                Rejected = model.Rejected,
                TvdbId = releaseInfo.TvdbId,
                TvRageId = releaseInfo.TvRageId,
                ImdbId = releaseInfo.ImdbId,
                TmdbId = releaseInfo.TmdbId,
                Rejections = model.Rejections.Select(r => r.Message).ToList(),
                PublishDate = releaseInfo.PublishDate,
                CommentUrl = releaseInfo.CommentUrl,
                DownloadUrl = releaseInfo.DownloadUrl,
                InfoUrl = releaseInfo.InfoUrl,
                IssueRequested = remoteIssue.IssueRequested,
                DownloadAllowed = remoteIssue.DownloadAllowed,

                // ReleaseWeight
                CustomFormatScore = remoteIssue.CustomFormatScore,
                CustomFormats = remoteIssue.CustomFormats?.ToResource(false),
                SceneMapping = remoteIssue.SceneMapping.ToResource(),

                MagnetUrl = torrentInfo.MagnetUrl,
                InfoHash = torrentInfo.InfoHash,
                Seeders = torrentInfo.Seeders,
                Leechers = (torrentInfo.Peers.HasValue && torrentInfo.Seeders.HasValue) ? (torrentInfo.Peers.Value - torrentInfo.Seeders.Value) : (int?)null,
                Protocol = releaseInfo.DownloadProtocol,
                IndexerFlags = (int)indexerFlags,

                IsDaily = parsedIssueInfo.IsDaily,
                IsAbsoluteNumbering = parsedIssueInfo.IsAbsoluteNumbering,
                IsPossibleSpecialIssue = parsedIssueInfo.IsPossibleSpecialIssue,
                Special = parsedIssueInfo.Special,
            };
        }

        public static ReleaseInfo ToModel(this ReleaseResource resource)
        {
            ReleaseInfo model;

            if (resource.Protocol == DownloadProtocol.Torrent)
            {
                model = new TorrentInfo
                {
                    MagnetUrl = resource.MagnetUrl,
                    InfoHash = resource.InfoHash,
                    Seeders = resource.Seeders,
                    Peers = (resource.Seeders.HasValue && resource.Leechers.HasValue) ? (resource.Seeders + resource.Leechers) : null,
                    IndexerFlags = (IndexerFlags)resource.IndexerFlags
                };
            }
            else
            {
                model = new ReleaseInfo();
            }

            model.Guid = resource.Guid;
            model.Title = resource.Title;
            model.Size = resource.Size;
            model.DownloadUrl = resource.DownloadUrl;
            model.InfoUrl = resource.InfoUrl;
            model.CommentUrl = resource.CommentUrl;
            model.IndexerId = resource.IndexerId;
            model.Indexer = resource.Indexer;
            model.DownloadProtocol = resource.Protocol;
            model.TvdbId = resource.TvdbId;
            model.TvRageId = resource.TvRageId;
            model.ImdbId = resource.ImdbId;
            model.TmdbId = resource.TmdbId;
            model.PublishDate = resource.PublishDate.ToUniversalTime();

            return model;
        }
    }

    public class ReleaseIssueResource
    {
        public int Id { get; set; }
        public int SeasonNumber { get; set; }
        public int IssueNumber { get; set; }
        public int? AbsoluteIssueNumber { get; set; }
        public string Title { get; set; }

        public ReleaseIssueResource()
        {
        }

        public ReleaseIssueResource(Issue issue)
        {
            Id = issue.Id;
            SeasonNumber = issue.SeasonNumber;
            IssueNumber = issue.IssueNumber;
            AbsoluteIssueNumber = issue.AbsoluteIssueNumber;
            Title = issue.Title;
        }
    }
}
