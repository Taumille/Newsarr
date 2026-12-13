using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookIssueFileMediaInfo
    {
        public WebhookIssueFileMediaInfo()
        {
        }

        public WebhookIssueFileMediaInfo(IssueFile issueFile)
        {
            AudioChannels = MediaInfoFormatter.FormatAudioChannels(issueFile.MediaInfo.PrimaryAudioStream);
            AudioCodec = MediaInfoFormatter.FormatAudioCodec(issueFile.MediaInfo.PrimaryAudioStream, issueFile.SceneName);
            AudioLanguages = issueFile.MediaInfo.AudioStreams?.Select(l => l.Language).Distinct().ToList();
            Height = issueFile.MediaInfo.Height;
            Width = issueFile.MediaInfo.Width;
            Subtitles = issueFile.MediaInfo.SubtitleStreams?.Select(l => l.Language).Distinct().ToList();
            VideoCodec = MediaInfoFormatter.FormatVideoCodec(issueFile.MediaInfo, issueFile.SceneName);
            VideoDynamicRange = MediaInfoFormatter.FormatVideoDynamicRange(issueFile.MediaInfo);
            VideoDynamicRangeType = MediaInfoFormatter.FormatVideoDynamicRangeType(issueFile.MediaInfo);
        }

        public decimal AudioChannels { get; set; }
        public string AudioCodec { get; set; }
        public List<string> AudioLanguages { get; set; }
        public int Height { get; set; }
        public int Width { get; set; }
        public List<string> Subtitles { get; set; }
        public string VideoCodec { get; set; }
        public string VideoDynamicRange { get; set; }
        public string VideoDynamicRangeType { get; set; }
    }
}
