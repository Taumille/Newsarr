using System;
using System.IO;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.RootFolders;

namespace NzbDrone.Core.Tv
{
    public interface IBuildNewspaperPaths
    {
        string BuildPath(Newspaper newspaper, bool useExistingRelativeFolder);
    }

    public class NewspaperPathBuilder : IBuildNewspaperPaths
    {
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IRootFolderService _rootFolderService;
        private readonly Logger _logger;

        public NewspaperPathBuilder(IBuildFileNames fileNameBuilder, IRootFolderService rootFolderService, Logger logger)
        {
            _fileNameBuilder = fileNameBuilder;
            _rootFolderService = rootFolderService;
            _logger = logger;
        }

        public string BuildPath(Newspaper newspaper, bool useExistingRelativeFolder)
        {
            if (newspaper.RootFolderPath.IsNullOrWhiteSpace())
            {
                throw new ArgumentException("Root folder was not provided", nameof(newspaper));
            }

            if (useExistingRelativeFolder && newspaper.Path.IsNotNullOrWhiteSpace())
            {
                var relativePath = GetExistingRelativePath(newspaper);
                return Path.Combine(newspaper.RootFolderPath, relativePath);
            }

            return Path.Combine(newspaper.RootFolderPath, _fileNameBuilder.GetNewspaperFolder(newspaper));
        }

        private string GetExistingRelativePath(Newspaper newspaper)
        {
            var rootFolderPath = _rootFolderService.GetBestRootFolderPath(newspaper.Path);

            if (rootFolderPath.IsParentPath(newspaper.Path))
            {
                return rootFolderPath.GetRelativePath(newspaper.Path);
            }

            var directoryName = newspaper.Path.GetDirectoryName();

            _logger.Warn("Unable to get relative path for newspaper path {0}, using newspaper folder name {1}", newspaper.Path, directoryName);

            return directoryName;
        }
    }
}
