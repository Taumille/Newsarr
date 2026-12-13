using System.IO;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Extras.Others
{
    public interface IOtherExtraFileRenamer
    {
        void RenameOtherExtraFile(Newspaper newspaper, string path);
    }

    public class OtherExtraFileRenamer : IOtherExtraFileRenamer
    {
        private readonly Logger _logger;
        private readonly IDiskProvider _diskProvider;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly INewspaperService _newspaperService;
        private readonly IOtherExtraFileService _otherExtraFileService;

        public OtherExtraFileRenamer(IOtherExtraFileService otherExtraFileService,
                                     INewspaperService newspaperService,
                                     IRecycleBinProvider recycleBinProvider,
                                     IDiskProvider diskProvider,
                                     Logger logger)
        {
            _logger = logger;
            _diskProvider = diskProvider;
            _recycleBinProvider = recycleBinProvider;
            _newspaperService = newspaperService;
            _otherExtraFileService = otherExtraFileService;
        }

        public void RenameOtherExtraFile(Newspaper newspaper, string path)
        {
            if (!_diskProvider.FileExists(path))
            {
                return;
            }

            var relativePath = newspaper.Path.GetRelativePath(path);
            var otherExtraFile = _otherExtraFileService.FindByPath(newspaper.Id, relativePath);

            if (otherExtraFile != null)
            {
                var newPath = path + "-orig";

                // Recycle an existing -orig file.
                RemoveOtherExtraFile(newspaper, newPath);

                // Rename the file to .*-orig
                _diskProvider.MoveFile(path, newPath);
                otherExtraFile.RelativePath = relativePath + "-orig";
                otherExtraFile.Extension += "-orig";
                _otherExtraFileService.Upsert(otherExtraFile);
            }
        }

        private void RemoveOtherExtraFile(Newspaper newspaper, string path)
        {
            if (!_diskProvider.FileExists(path))
            {
                return;
            }

            var relativePath = newspaper.Path.GetRelativePath(path);
            var otherExtraFile = _otherExtraFileService.FindByPath(newspaper.Id, relativePath);

            if (otherExtraFile != null)
            {
                var subfolder = Path.GetDirectoryName(relativePath);
                _recycleBinProvider.DeleteFile(path, subfolder);
                _otherExtraFileService.Delete(otherExtraFile.Id);
            }
        }
    }
}
