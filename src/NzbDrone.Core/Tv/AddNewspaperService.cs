using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Tv
{
    public interface IAddNewspaperService
    {
        Newspaper AddNewspaper(Newspaper newNewspaper);
        List<Newspaper> AddNewspaper(List<Newspaper> newNewspaper, bool ignoreErrors = false);
    }

    public class AddNewspaperService : IAddNewspaperService
    {
        private readonly INewspaperService _newspaperService;
        private readonly IProvideNewspaperInfo _newspaperInfo;
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IAddNewspaperValidator _addNewspaperValidator;
        private readonly Logger _logger;

        public AddNewspaperService(INewspaperService newspaperService,
                                IProvideNewspaperInfo newspaperInfo,
                                IBuildFileNames fileNameBuilder,
                                IAddNewspaperValidator addNewspaperValidator,
                                Logger logger)
        {
            _newspaperService = newspaperService;
            _newspaperInfo = newspaperInfo;
            _fileNameBuilder = fileNameBuilder;
            _addNewspaperValidator = addNewspaperValidator;
            _logger = logger;
        }

        public Newspaper AddNewspaper(Newspaper newNewspaper)
        {
            Ensure.That(newNewspaper, () => newNewspaper).IsNotNull();

            newNewspaper = AddSkyhookData(newNewspaper);
            newNewspaper = SetPropertiesAndValidate(newNewspaper);

            _logger.Info("Adding Newspaper {0} Path: [{1}]", newNewspaper, newNewspaper.Path);
            _newspaperService.AddNewspaper(newNewspaper);

            return newNewspaper;
        }

        public List<Newspaper> AddNewspaper(List<Newspaper> newNewspaper, bool ignoreErrors = false)
        {
            var added = DateTime.UtcNow;
            var newspaperToAdd = new List<Newspaper>();
            var existingNewspaperTvdbIds = _newspaperService.AllNewspaperTvdbIds();

            foreach (var s in newNewspaper)
            {
                if (s.Path.IsNullOrWhiteSpace())
                {
                    _logger.Info("Adding Newspaper {0} Root Folder Path: [{1}]", s, s.RootFolderPath);
                }
                else
                {
                    _logger.Info("Adding Newspaper {0} Path: [{1}]", s, s.Path);
                }

                try
                {
                    var newspaper = AddSkyhookData(s);
                    newspaper = SetPropertiesAndValidate(newspaper);
                    newspaper.Added = added;
                    if (existingNewspaperTvdbIds.ContainsValue(newspaper.TvdbId))
                    {
                        _logger.Debug("TVDB ID {0} was not added due to validation failure: Newspaper {1} already exists in database", s.TvdbId, s);
                        continue;
                    }

                    if (newspaperToAdd.Any(f => f.TvdbId == newspaper.TvdbId))
                    {
                        _logger.Trace("TVDB ID {0} was already added from another import list, not adding newspaper {1} again", s.TvdbId, s);
                        continue;
                    }

                    newspaperToAdd.Add(newspaper);
                }
                catch (ValidationException ex)
                {
                    if (!ignoreErrors)
                    {
                        throw;
                    }

                    _logger.Debug("Newspaper {0} with TVDB ID {1} was not added due to validation failures. {2}", s, s.TvdbId, ex.Message);
                }
            }

            return _newspaperService.AddNewspaper(newspaperToAdd);
        }

        private Newspaper AddSkyhookData(Newspaper newNewspaper)
        {
            Tuple<Newspaper, List<Issue>> tuple;

            try
            {
                tuple = _newspaperInfo.GetNewspaperInfo(newNewspaper.TvdbId, newNewspaper.Language, newNewspaper.SeasonType);
            }
            catch (NewspaperNotFoundException)
            {
                _logger.Error("Newspaper {0} with TVDB ID {1} was not found, it may have been removed from TheTVDB. Path: {2}", newNewspaper, newNewspaper.TvdbId, newNewspaper.Path);

                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("TvdbId", $"A newspaper with this ID was not found. Path: {newNewspaper.Path}", newNewspaper.TvdbId)
                                              });
            }

            var newspaper = tuple.Item1;

            // If seasons were passed in on the new newspaper use them, otherwise use the seasons from Skyhook
            newNewspaper.Seasons = newNewspaper.Seasons != null && newNewspaper.Seasons.Any() ? newNewspaper.Seasons : newspaper.Seasons;

            newspaper.ApplyChanges(newNewspaper);

            return newspaper;
        }

        private Newspaper SetPropertiesAndValidate(Newspaper newNewspaper)
        {
            if (string.IsNullOrWhiteSpace(newNewspaper.Path))
            {
                var folderName = _fileNameBuilder.GetNewspaperFolder(newNewspaper);
                newNewspaper.Path = Path.Combine(newNewspaper.RootFolderPath, folderName);
            }

            newNewspaper.CleanTitle = newNewspaper.Title.CleanNewspaperTitle();
            newNewspaper.SortTitle = NewspaperTitleNormalizer.Normalize(newNewspaper.Title, newNewspaper.TvdbId);
            newNewspaper.Added = DateTime.UtcNow;

            if (newNewspaper.AddOptions != null && newNewspaper.AddOptions.Monitor == MonitorTypes.None)
            {
                newNewspaper.Monitored = false;
            }

            var validationResult = _addNewspaperValidator.Validate(newNewspaper);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            return newNewspaper;
        }
    }
}
