using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.DecisionEngine
{
    public class DownloadDecisionComparer : IComparer<DownloadDecision>
    {
        private readonly IConfigService _configService;
        private readonly IDelayProfileService _delayProfileService;

        public delegate int CompareDelegate(DownloadDecision x, DownloadDecision y);
        public delegate int CompareDelegate<TSubject, TValue>(DownloadDecision x, DownloadDecision y);

        public DownloadDecisionComparer(IConfigService configService, IDelayProfileService delayProfileService)
        {
            _configService = configService;
            _delayProfileService = delayProfileService;
        }

        public int Compare(DownloadDecision x, DownloadDecision y)
        {
            var comparers = new List<CompareDelegate>
            {
                CompareQuality,
                CompareCustomFormatScore,
                CompareProtocol,
                CompareIssueCount,
                CompareIssueNumber,
                CompareIndexerPriority,
                ComparePeersIfTorrent,
                CompareAgeIfUsenet,
                CompareSize
            };

            return comparers.Select(comparer => comparer(x, y)).FirstOrDefault(result => result != 0);
        }

        private int CompareBy<TSubject, TValue>(TSubject left, TSubject right, Func<TSubject, TValue> funcValue)
            where TValue : IComparable<TValue>
        {
            var leftValue = funcValue(left);
            var rightValue = funcValue(right);

            return leftValue.CompareTo(rightValue);
        }

        private int CompareByReverse<TSubject, TValue>(TSubject left, TSubject right, Func<TSubject, TValue> funcValue)
            where TValue : IComparable<TValue>
        {
            return CompareBy(left, right, funcValue) * -1;
        }

        private int CompareAll(params int[] comparers)
        {
            return comparers.Select(comparer => comparer).FirstOrDefault(result => result != 0);
        }

        private int CompareIndexerPriority(DownloadDecision x, DownloadDecision y)
        {
            return CompareByReverse(x.RemoteIssue.Release, y.RemoteIssue.Release, release => release.IndexerPriority);
        }

        private int CompareQuality(DownloadDecision x, DownloadDecision y)
        {
            if (_configService.DownloadPropersAndRepacks == ProperDownloadTypes.DoNotPrefer)
            {
                return CompareBy(x.RemoteIssue, y.RemoteIssue, remoteIssue => remoteIssue.Newspaper.QualityProfile.Value.GetIndex(remoteIssue.ParsedIssueInfo.Quality.Quality));
            }

            return CompareAll(
                CompareBy(x.RemoteIssue, y.RemoteIssue, remoteIssue => remoteIssue.Newspaper.QualityProfile.Value.GetIndex(remoteIssue.ParsedIssueInfo.Quality.Quality)),
                CompareBy(x.RemoteIssue, y.RemoteIssue, remoteIssue => remoteIssue.ParsedIssueInfo.Quality.Revision));
        }

        private int CompareCustomFormatScore(DownloadDecision x, DownloadDecision y)
        {
            return CompareBy(x.RemoteIssue, y.RemoteIssue, remoteMovie => remoteMovie.CustomFormatScore);
        }

        private int CompareProtocol(DownloadDecision x, DownloadDecision y)
        {
            var result = CompareBy(x.RemoteIssue, y.RemoteIssue, remoteIssue =>
            {
                var delayProfile = _delayProfileService.BestForTags(remoteIssue.Newspaper.Tags);
                var downloadProtocol = remoteIssue.Release.DownloadProtocol;
                return downloadProtocol == delayProfile.PreferredProtocol;
            });

            return result;
        }

        private int CompareIssueCount(DownloadDecision x, DownloadDecision y)
        {
            var seasonPackCompare = CompareBy(x.RemoteIssue,
                y.RemoteIssue,
                remoteIssue => remoteIssue.ParsedIssueInfo.FullSeason);

            if (seasonPackCompare != 0)
            {
                return seasonPackCompare;
            }

            if (x.RemoteIssue.Newspaper.NewspaperType == NewspaperTypes.Anime &&
                y.RemoteIssue.Newspaper.NewspaperType == NewspaperTypes.Anime)
            {
                return CompareBy(x.RemoteIssue, y.RemoteIssue, remoteIssue => remoteIssue.Issues.Count);
            }

            return CompareByReverse(x.RemoteIssue, y.RemoteIssue, remoteIssue => remoteIssue.Issues.Count);
        }

        private int CompareIssueNumber(DownloadDecision x, DownloadDecision y)
        {
            return CompareByReverse(x.RemoteIssue, y.RemoteIssue, remoteIssue => remoteIssue.Issues.Select(e => e.IssueNumber).MinOrDefault());
        }

        private int ComparePeersIfTorrent(DownloadDecision x, DownloadDecision y)
        {
            // Different protocols should get caught when checking the preferred protocol,
            // since we're dealing with the same newspaper in our comparisons
            if (x.RemoteIssue.Release.DownloadProtocol != DownloadProtocol.Torrent ||
                y.RemoteIssue.Release.DownloadProtocol != DownloadProtocol.Torrent)
            {
                return 0;
            }

            return CompareAll(
                CompareBy(x.RemoteIssue, y.RemoteIssue, remoteIssue =>
                {
                    var seeders = TorrentInfo.GetSeeders(remoteIssue.Release);

                    return seeders.HasValue && seeders.Value > 0 ? Math.Round(Math.Log10(seeders.Value)) : 0;
                }),
                CompareBy(x.RemoteIssue, y.RemoteIssue, remoteIssue =>
                {
                    var peers = TorrentInfo.GetPeers(remoteIssue.Release);

                    return peers.HasValue && peers.Value > 0 ? Math.Round(Math.Log10(peers.Value)) : 0;
                }));
        }

        private int CompareAgeIfUsenet(DownloadDecision x, DownloadDecision y)
        {
            if (x.RemoteIssue.Release.DownloadProtocol != DownloadProtocol.Usenet ||
                y.RemoteIssue.Release.DownloadProtocol != DownloadProtocol.Usenet)
            {
                return 0;
            }

            return CompareBy(x.RemoteIssue, y.RemoteIssue, remoteIssue =>
            {
                var ageHours = remoteIssue.Release.AgeHours;
                var age = remoteIssue.Release.Age;

                if (ageHours < 1)
                {
                    return 1000;
                }

                if (ageHours <= 24)
                {
                    return 100;
                }

                if (age <= 7)
                {
                    return 10;
                }

                return Math.Round(Math.Log10(age)) * -1;
            });
        }

        private int CompareSize(DownloadDecision x, DownloadDecision y)
        {
            var sizeCompare =  CompareBy(x.RemoteIssue, y.RemoteIssue, remoteIssue =>
            {
                var qualityProfile = remoteIssue.Newspaper.QualityProfile.Value;
                var qualityIndex = qualityProfile.GetIndex(remoteIssue.ParsedIssueInfo.Quality.Quality, true);
                var qualityOrGroup = qualityProfile.Items[qualityIndex.Index];
                var item = qualityOrGroup.Quality == null ? qualityOrGroup.Items[qualityIndex.GroupIndex] : qualityOrGroup;
                var preferredSize = item.PreferredSize;
                var runtime = GetRuntime(remoteIssue);

                // If no value for preferred it means unlimited so fallback to sort largest is best
                if (preferredSize.HasValue && runtime > 0)
                {
                    var preferredReleaseSize = runtime * preferredSize.Value.Megabytes();

                    // Calculate closest to the preferred size
                    return Math.Abs((remoteIssue.Release.Size - preferredReleaseSize).Round(200.Megabytes())) * (-1);
                }
                else
                {
                    return remoteIssue.Release.Size.Round(200.Megabytes());
                }
            });

            return sizeCompare;
        }

        private static int GetRuntime(RemoteIssue remoteIssue)
        {
            if (remoteIssue.Issues.Count == 0)
            {
                return remoteIssue.Newspaper.Runtime;
            }

            return remoteIssue.Issues.Sum(issue => issue.Runtime > 0 ? issue.Runtime : remoteIssue.Newspaper.Runtime);
        }
    }
}
