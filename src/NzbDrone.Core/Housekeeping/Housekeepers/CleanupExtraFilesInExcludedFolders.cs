using System.IO;
using System.Linq;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class CleanupExtraFilesInExcludedFolders : IHousekeepingTask
    {
        private readonly IExtraFileRepository<OtherExtraFile> _extraFileRepository;
        private readonly INewspaperService _newspaperService;
        private readonly IDiskScanService _diskScanService;

        public CleanupExtraFilesInExcludedFolders(IExtraFileRepository<OtherExtraFile> extraFileRepository, INewspaperService newspaperService, IDiskScanService diskScanService)
        {
            _extraFileRepository = extraFileRepository;
            _newspaperService = newspaperService;
            _diskScanService = diskScanService;
        }

        public void Clean()
        {
            var allNewspaper = _newspaperService.GetAllNewspaper();

            foreach (var newspaper in allNewspaper)
            {
                var extraFiles = _extraFileRepository.GetFilesByNewspaper(newspaper.Id);
                var filteredExtraFiles = _diskScanService.FilterPaths(newspaper.Path, extraFiles.Select(e => Path.Combine(newspaper.Path, e.RelativePath)));

                if (filteredExtraFiles.Count == extraFiles.Count)
                {
                    continue;
                }

                var excludedExtraFiles = extraFiles.Where(e => !filteredExtraFiles.Contains(Path.Combine(e.RelativePath))).ToList();

                if (excludedExtraFiles.Any())
                {
                    _extraFileRepository.DeleteMany(excludedExtraFiles.Select(e => e.Id));
                }
            }
        }
    }
}
