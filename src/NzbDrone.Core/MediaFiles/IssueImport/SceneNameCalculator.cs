using System.IO;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport
{
    public static class SceneNameCalculator
    {
        public static string GetSceneName(LocalIssue localIssue)
        {
            var otherVideoFiles = localIssue.OtherVideoFiles;
            var downloadClientInfo = localIssue.DownloadClientIssueInfo;

            if (!otherVideoFiles && downloadClientInfo != null && !downloadClientInfo.FullSeason)
            {
                return FileExtensions.RemoveFileExtension(downloadClientInfo.ReleaseTitle);
            }

            var fileName = Path.GetFileNameWithoutExtension(localIssue.Path.CleanFilePath());

            if (SceneChecker.IsSceneTitle(fileName))
            {
                return fileName;
            }

            var folderTitle = localIssue.FolderIssueInfo?.ReleaseTitle;

            if (!otherVideoFiles &&
                localIssue.FolderIssueInfo?.FullSeason == false &&
                folderTitle.IsNotNullOrWhiteSpace() &&
                SceneChecker.IsSceneTitle(folderTitle))
            {
                return folderTitle;
            }

            return null;
        }
    }
}
