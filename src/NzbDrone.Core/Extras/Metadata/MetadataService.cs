using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Extras.Metadata
{
    public class MetadataService : ExtraFileManager<MetadataFile>
    {
        private readonly IMetadataFactory _metadataFactory;
        private readonly ICleanMetadataService _cleanMetadataService;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IOtherExtraFileRenamer _otherExtraFileRenamer;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IDiskProvider _diskProvider;
        private readonly IHttpClient _httpClient;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly IMetadataFileService _metadataFileService;
        private readonly Logger _logger;

        public MetadataService(IConfigService configService,
                               IDiskProvider diskProvider,
                               IDiskTransferService diskTransferService,
                               IRecycleBinProvider recycleBinProvider,
                               IOtherExtraFileRenamer otherExtraFileRenamer,
                               IMetadataFactory metadataFactory,
                               ICleanMetadataService cleanMetadataService,
                               IHttpClient httpClient,
                               IMediaFileAttributeService mediaFileAttributeService,
                               IMetadataFileService metadataFileService,
                               Logger logger)
            : base(configService, diskProvider, diskTransferService, logger)
        {
            _metadataFactory = metadataFactory;
            _cleanMetadataService = cleanMetadataService;
            _otherExtraFileRenamer = otherExtraFileRenamer;
            _recycleBinProvider = recycleBinProvider;
            _diskTransferService = diskTransferService;
            _diskProvider = diskProvider;
            _httpClient = httpClient;
            _mediaFileAttributeService = mediaFileAttributeService;
            _metadataFileService = metadataFileService;
            _logger = logger;
        }

        public override int Order => 0;

        public override IEnumerable<ExtraFile> CreateAfterMediaCoverUpdate(Newspaper newspaper)
        {
            var metadataFiles = _metadataFileService.GetFilesByNewspaper(newspaper.Id);
            _cleanMetadataService.Clean(newspaper);

            if (!_diskProvider.FolderExists(newspaper.Path))
            {
                _logger.Info("Newspaper folder does not exist, skipping metadata image creation");
                return Enumerable.Empty<MetadataFile>();
            }

            var files = new List<MetadataFile>();

            foreach (var consumer in _metadataFactory.Enabled())
            {
                var consumerFiles = GetMetadataFilesForConsumer(consumer, metadataFiles);

                files.AddRange(ProcessNewspaperImages(consumer, newspaper, consumerFiles));
            }

            _metadataFileService.Upsert(files);

            return files;
        }

        public override IEnumerable<ExtraFile> CreateAfterNewspaperScan(Newspaper newspaper, List<IssueFile> issueFiles)
        {
            var metadataFiles = _metadataFileService.GetFilesByNewspaper(newspaper.Id);
            _cleanMetadataService.Clean(newspaper);

            if (!_diskProvider.FolderExists(newspaper.Path))
            {
                _logger.Info("Newspaper folder does not exist, skipping metadata creation");
                return Enumerable.Empty<MetadataFile>();
            }

            var files = new List<MetadataFile>();

            foreach (var consumer in _metadataFactory.Enabled())
            {
                var consumerFiles = GetMetadataFilesForConsumer(consumer, metadataFiles);

                files.AddIfNotNull(ProcessNewspaperMetadata(consumer, newspaper, consumerFiles, NewspaperMetadataReason.Scan));
                files.AddRange(ProcessNewspaperImages(consumer, newspaper, consumerFiles));
                files.AddRange(ProcessSeasonImages(consumer, newspaper, consumerFiles));

                foreach (var issueFile in issueFiles)
                {
                    files.AddIfNotNull(ProcessIssueMetadata(consumer, newspaper, issueFile, consumerFiles));
                    files.AddRange(ProcessIssueImages(consumer, newspaper, issueFile, consumerFiles));
                }
            }

            _metadataFileService.Upsert(files);

            return files;
        }

        public override IEnumerable<ExtraFile> CreateAfterIssuesImported(Newspaper newspaper)
        {
            var metadataFiles = _metadataFileService.GetFilesByNewspaper(newspaper.Id);
            _cleanMetadataService.Clean(newspaper);

            if (!_diskProvider.FolderExists(newspaper.Path))
            {
                _logger.Info("Newspaper folder does not exist, skipping metadata creation");
                return Enumerable.Empty<MetadataFile>();
            }

            var files = new List<MetadataFile>();

            foreach (var consumer in _metadataFactory.Enabled())
            {
                var consumerFiles = GetMetadataFilesForConsumer(consumer, metadataFiles);

                files.AddIfNotNull(ProcessNewspaperMetadata(consumer, newspaper, consumerFiles, NewspaperMetadataReason.IssuesImported));
            }

            _metadataFileService.Upsert(files);

            return files;
        }

        public override IEnumerable<ExtraFile> CreateAfterIssueImport(Newspaper newspaper, IssueFile issueFile)
        {
            var files = new List<MetadataFile>();

            foreach (var consumer in _metadataFactory.Enabled())
            {
                files.AddIfNotNull(ProcessIssueMetadata(consumer, newspaper, issueFile, new List<MetadataFile>()));
                files.AddRange(ProcessIssueImages(consumer, newspaper, issueFile, new List<MetadataFile>()));
            }

            _metadataFileService.Upsert(files);

            return files;
        }

        public override IEnumerable<ExtraFile> CreateAfterIssueFolder(Newspaper newspaper, string newspaperFolder, string seasonFolder)
        {
            var metadataFiles = _metadataFileService.GetFilesByNewspaper(newspaper.Id);

            if (newspaperFolder.IsNullOrWhiteSpace() && seasonFolder.IsNullOrWhiteSpace())
            {
                return Array.Empty<MetadataFile>();
            }

            var files = new List<MetadataFile>();

            foreach (var consumer in _metadataFactory.Enabled())
            {
                var consumerFiles = GetMetadataFilesForConsumer(consumer, metadataFiles);

                if (newspaperFolder.IsNotNullOrWhiteSpace())
                {
                    files.AddIfNotNull(ProcessNewspaperMetadata(consumer, newspaper, consumerFiles, NewspaperMetadataReason.IssueFolderCreated));
                    files.AddRange(ProcessNewspaperImages(consumer, newspaper, consumerFiles));
                }

                if (seasonFolder.IsNotNullOrWhiteSpace())
                {
                    files.AddRange(ProcessSeasonImages(consumer, newspaper, consumerFiles));
                }
            }

            _metadataFileService.Upsert(files);

            return files;
        }

        public override IEnumerable<ExtraFile> MoveFilesAfterRename(Newspaper newspaper, List<IssueFile> issueFiles)
        {
            var metadataFiles = _metadataFileService.GetFilesByNewspaper(newspaper.Id);
            var movedFiles = new List<MetadataFile>();

            // TODO: Move IssueImage and IssueMetadata metadata files, instead of relying on consumers to do it
            // (Xbmc's IssueImage is more than just the extension)

            foreach (var consumer in _metadataFactory.GetAvailableProviders())
            {
                foreach (var issueFile in issueFiles)
                {
                    var metadataFilesForConsumer = GetMetadataFilesForConsumer(consumer, metadataFiles).Where(m => m.IssueFileId == issueFile.Id).ToList();

                    foreach (var metadataFile in metadataFilesForConsumer)
                    {
                        var newFileName = consumer.GetFilenameAfterMove(newspaper, issueFile, metadataFile);
                        var existingFileName = Path.Combine(newspaper.Path, metadataFile.RelativePath);

                        if (newFileName.PathNotEquals(existingFileName))
                        {
                            try
                            {
                                _diskProvider.MoveFile(existingFileName, newFileName);
                                metadataFile.RelativePath = newspaper.Path.GetRelativePath(newFileName);
                                movedFiles.Add(metadataFile);
                            }
                            catch (Exception ex)
                            {
                                _logger.Warn(ex, "Unable to move metadata file after rename: {0}", existingFileName);
                            }
                        }
                    }
                }
            }

            _metadataFileService.Upsert(movedFiles);

            return movedFiles;
        }

        public override bool CanImportFile(LocalIssue localIssue, IssueFile issueFile, string path, string extension, bool readOnly)
        {
            return false;
        }

        public override IEnumerable<ExtraFile> ImportFiles(LocalIssue localIssue, IssueFile issueFile, List<string> files, bool isReadOnly)
        {
            return Enumerable.Empty<ExtraFile>();
        }

        private List<MetadataFile> GetMetadataFilesForConsumer(IMetadata consumer, List<MetadataFile> newspaperMetadata)
        {
            return newspaperMetadata.Where(c => c.Consumer == consumer.GetType().Name).ToList();
        }

        private MetadataFile ProcessNewspaperMetadata(IMetadata consumer, Newspaper newspaper, List<MetadataFile> existingMetadataFiles, NewspaperMetadataReason reason)
        {
            var newspaperMetadata = consumer.NewspaperMetadata(newspaper, reason);

            if (newspaperMetadata == null)
            {
                return null;
            }

            var hash = newspaperMetadata.Contents.SHA256Hash();

            var metadata = GetMetadataFile(newspaper, existingMetadataFiles, e => e.Type == MetadataType.NewspaperMetadata) ??
                               new MetadataFile
                               {
                                   NewspaperId = newspaper.Id,
                                   Consumer = consumer.GetType().Name,
                                   Type = MetadataType.NewspaperMetadata
                               };

            if (hash == metadata.Hash)
            {
                if (newspaperMetadata.RelativePath != metadata.RelativePath)
                {
                    metadata.RelativePath = newspaperMetadata.RelativePath;

                    return metadata;
                }

                return null;
            }

            var fullPath = Path.Combine(newspaper.Path, newspaperMetadata.RelativePath);

            _logger.Debug("Writing Newspaper Metadata to: {0}", fullPath);
            SaveMetadataFile(fullPath, newspaperMetadata.Contents);

            metadata.Hash = hash;
            metadata.RelativePath = newspaperMetadata.RelativePath;
            metadata.Extension = Path.GetExtension(fullPath);

            return metadata;
        }

        private MetadataFile ProcessIssueMetadata(IMetadata consumer, Newspaper newspaper, IssueFile issueFile, List<MetadataFile> existingMetadataFiles)
        {
            var issueMetadata = consumer.IssueMetadata(newspaper, issueFile);

            if (issueMetadata == null)
            {
                return null;
            }

            var fullPath = Path.Combine(newspaper.Path, issueMetadata.RelativePath);

            _otherExtraFileRenamer.RenameOtherExtraFile(newspaper, fullPath);

            var existingMetadata = GetMetadataFile(newspaper, existingMetadataFiles, c => c.Type == MetadataType.IssueMetadata &&
                                                                                  c.IssueFileId == issueFile.Id);

            if (existingMetadata != null)
            {
                var existingFullPath = Path.Combine(newspaper.Path, existingMetadata.RelativePath);
                if (fullPath.PathNotEquals(existingFullPath))
                {
                    _diskTransferService.TransferFile(existingFullPath, fullPath, TransferMode.Move);
                    existingMetadata.RelativePath = issueMetadata.RelativePath;
                }
            }

            var hash = issueMetadata.Contents.SHA256Hash();

            var metadata = existingMetadata ??
                           new MetadataFile
                           {
                               NewspaperId = newspaper.Id,
                               SeasonNumber = issueFile.SeasonNumber,
                               IssueFileId = issueFile.Id,
                               Consumer = consumer.GetType().Name,
                               Type = MetadataType.IssueMetadata,
                               RelativePath = issueMetadata.RelativePath,
                               Extension = Path.GetExtension(fullPath)
                           };

            if (hash == metadata.Hash)
            {
                return null;
            }

            _logger.Debug("Writing Issue Metadata to: {0}", fullPath);
            SaveMetadataFile(fullPath, issueMetadata.Contents);

            metadata.Hash = hash;

            return metadata;
        }

        private List<MetadataFile> ProcessNewspaperImages(IMetadata consumer, Newspaper newspaper, List<MetadataFile> existingMetadataFiles)
        {
            var result = new List<MetadataFile>();

            foreach (var image in consumer.NewspaperImages(newspaper))
            {
                var fullPath = Path.Combine(newspaper.Path, image.RelativePath);

                if (_diskProvider.FileExists(fullPath))
                {
                    _logger.Debug("Newspaper image already exists: {0}", fullPath);
                    continue;
                }

                _otherExtraFileRenamer.RenameOtherExtraFile(newspaper, fullPath);

                var metadata = GetMetadataFile(newspaper, existingMetadataFiles, c => c.Type == MetadataType.NewspaperImage &&
                                                                              c.RelativePath == image.RelativePath) ??
                               new MetadataFile
                               {
                                   NewspaperId = newspaper.Id,
                                   Consumer = consumer.GetType().Name,
                                   Type = MetadataType.NewspaperImage,
                                   RelativePath = image.RelativePath,
                                   Extension = Path.GetExtension(fullPath)
                               };

                DownloadImage(newspaper, image);

                result.Add(metadata);
            }

            return result;
        }

        private List<MetadataFile> ProcessSeasonImages(IMetadata consumer, Newspaper newspaper, List<MetadataFile> existingMetadataFiles)
        {
            var result = new List<MetadataFile>();

            foreach (var season in newspaper.Seasons)
            {
                foreach (var image in consumer.SeasonImages(newspaper, season))
                {
                    var fullPath = Path.Combine(newspaper.Path, image.RelativePath);

                    if (_diskProvider.FileExists(fullPath))
                    {
                        _logger.Debug("Season image already exists: {0}", fullPath);
                        continue;
                    }

                    _otherExtraFileRenamer.RenameOtherExtraFile(newspaper, fullPath);

                    var metadata = GetMetadataFile(newspaper, existingMetadataFiles, c => c.Type == MetadataType.SeasonImage &&
                                                                                  c.SeasonNumber == season.SeasonNumber &&
                                                                                  c.RelativePath == image.RelativePath) ??
                                new MetadataFile
                                {
                                    NewspaperId = newspaper.Id,
                                    SeasonNumber = season.SeasonNumber,
                                    Consumer = consumer.GetType().Name,
                                    Type = MetadataType.SeasonImage,
                                    RelativePath = image.RelativePath,
                                    Extension = Path.GetExtension(fullPath)
                                };

                    DownloadImage(newspaper, image);

                    result.Add(metadata);
                }
            }

            return result;
        }

        private List<MetadataFile> ProcessIssueImages(IMetadata consumer, Newspaper newspaper, IssueFile issueFile, List<MetadataFile> existingMetadataFiles)
        {
            var result = new List<MetadataFile>();

            foreach (var image in consumer.IssueImages(newspaper, issueFile))
            {
                var fullPath = Path.Combine(newspaper.Path, image.RelativePath);

                if (_diskProvider.FileExists(fullPath))
                {
                    _logger.Debug("Issue image already exists: {0}", fullPath);
                    continue;
                }

                _otherExtraFileRenamer.RenameOtherExtraFile(newspaper, fullPath);

                var existingMetadata = GetMetadataFile(newspaper, existingMetadataFiles, c => c.Type == MetadataType.IssueImage &&
                                                                                      c.IssueFileId == issueFile.Id);

                if (existingMetadata != null)
                {
                    var existingFullPath = Path.Combine(newspaper.Path, existingMetadata.RelativePath);
                    if (fullPath.PathNotEquals(existingFullPath))
                    {
                        _diskTransferService.TransferFile(existingFullPath, fullPath, TransferMode.Move);
                        existingMetadata.RelativePath = image.RelativePath;

                        return new List<MetadataFile> { existingMetadata };
                    }
                }

                var metadata = existingMetadata ??
                               new MetadataFile
                               {
                                   NewspaperId = newspaper.Id,
                                   SeasonNumber = issueFile.SeasonNumber,
                                   IssueFileId = issueFile.Id,
                                   Consumer = consumer.GetType().Name,
                                   Type = MetadataType.IssueImage,
                                   RelativePath = image.RelativePath,
                                   Extension = Path.GetExtension(fullPath)
                               };

                DownloadImage(newspaper, image);

                result.Add(metadata);
            }

            return result;
        }

        private void DownloadImage(Newspaper newspaper, ImageFileResult image)
        {
            var fullPath = Path.Combine(newspaper.Path, image.RelativePath);
            var downloaded = true;

            try
            {
                if (image.Url.StartsWith("http"))
                {
                    _httpClient.DownloadFile(image.Url, fullPath);
                }
                else if (_diskProvider.FileExists(image.Url))
                {
                    _diskProvider.CopyFile(image.Url, fullPath);
                }
                else
                {
                    downloaded = false;
                }

                if (downloaded)
                {
                    _mediaFileAttributeService.SetFilePermissions(fullPath);
                }
            }
            catch (HttpException ex)
            {
                _logger.Warn(ex, "Couldn't download image {0} for {1}. {2}", image.Url, newspaper, ex.Message);
            }
            catch (WebException ex)
            {
                _logger.Warn(ex, "Couldn't download image {0} for {1}. {2}", image.Url, newspaper, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Couldn't download image {0} for {1}. {2}", image.Url, newspaper, ex.Message);
            }
        }

        private void SaveMetadataFile(string path, string contents)
        {
            _diskProvider.WriteAllText(path, contents);
            _mediaFileAttributeService.SetFilePermissions(path);
        }

        private MetadataFile GetMetadataFile(Newspaper newspaper, List<MetadataFile> existingMetadataFiles, Func<MetadataFile, bool> predicate)
        {
            var matchingMetadataFiles = existingMetadataFiles.Where(predicate).ToList();

            if (matchingMetadataFiles.Empty())
            {
                return null;
            }

            // Remove duplicate metadata files from DB and disk
            foreach (var file in matchingMetadataFiles.Skip(1))
            {
                var path = Path.Combine(newspaper.Path, file.RelativePath);

                _logger.Debug("Removing duplicate Metadata file: {0}", path);

                var subfolder = _diskProvider.GetParentFolder(newspaper.Path).GetRelativePath(_diskProvider.GetParentFolder(path));
                _recycleBinProvider.DeleteFile(path, subfolder);
                _metadataFileService.Delete(file.Id);
            }

            return matchingMetadataFiles.First();
        }
    }
}
