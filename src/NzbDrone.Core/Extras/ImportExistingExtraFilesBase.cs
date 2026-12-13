using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Extras
{
    public abstract class ImportExistingExtraFilesBase<TExtraFile> : IImportExistingExtraFiles
        where TExtraFile : ExtraFile, new()
    {
        private readonly IExtraFileService<TExtraFile> _extraFileService;

        public ImportExistingExtraFilesBase(IExtraFileService<TExtraFile> extraFileService)
        {
            _extraFileService = extraFileService;
        }

        public abstract int Order { get; }
        public abstract IEnumerable<ExtraFile> ProcessFiles(Newspaper newspaper, List<string> filesOnDisk, List<string> importedFiles, string fileNameBeforeRename);

        public virtual ImportExistingExtraFileFilterResult<TExtraFile> FilterAndClean(Newspaper newspaper, List<string> filesOnDisk, List<string> importedFiles, bool keepExistingEntries)
        {
            var newspaperFiles = _extraFileService.GetFilesByNewspaper(newspaper.Id);

            if (keepExistingEntries)
            {
                var incompleteImports = newspaperFiles.IntersectBy(f => Path.Combine(newspaper.Path, f.RelativePath), filesOnDisk, i => i, PathEqualityComparer.Instance).Select(f => f.Id);

                _extraFileService.DeleteMany(incompleteImports);

                return Filter(newspaper, filesOnDisk, importedFiles, new List<TExtraFile>());
            }

            Clean(newspaper, filesOnDisk, importedFiles, newspaperFiles);

            return Filter(newspaper, filesOnDisk, importedFiles, newspaperFiles);
        }

        private ImportExistingExtraFileFilterResult<TExtraFile> Filter(Newspaper newspaper, List<string> filesOnDisk, List<string> importedFiles, List<TExtraFile> newspaperFiles)
        {
            var previouslyImported = newspaperFiles.IntersectBy(s => Path.Combine(newspaper.Path, s.RelativePath), filesOnDisk, f => f, PathEqualityComparer.Instance).ToList();
            var filteredFiles = filesOnDisk.Except(previouslyImported.Select(f => Path.Combine(newspaper.Path, f.RelativePath)).ToList(), PathEqualityComparer.Instance)
                                           .Except(importedFiles, PathEqualityComparer.Instance)
                                           .ToList();

            // Return files that are already imported so they aren't imported again by other importers.
            // Filter out files that were previously imported and as well as ones imported by other importers.
            return new ImportExistingExtraFileFilterResult<TExtraFile>(previouslyImported, filteredFiles);
        }

        private void Clean(Newspaper newspaper, List<string> filesOnDisk, List<string> importedFiles, List<TExtraFile> newspaperFiles)
        {
            var alreadyImportedFileIds = newspaperFiles.IntersectBy(f => Path.Combine(newspaper.Path, f.RelativePath), importedFiles, i => i, PathEqualityComparer.Instance)
                .Select(f => f.Id);

            var deletedFiles = newspaperFiles.ExceptBy(f => Path.Combine(newspaper.Path, f.RelativePath), filesOnDisk, i => i, PathEqualityComparer.Instance)
                .Select(f => f.Id);

            _extraFileService.DeleteMany(alreadyImportedFileIds);
            _extraFileService.DeleteMany(deletedFiles);
        }
    }
}
