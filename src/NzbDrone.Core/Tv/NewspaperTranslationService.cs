using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Tv
{
    public interface INewspaperTranslationService
    {
        List<NewspaperTranslation> GetTranslations();
        List<NewspaperTranslation> GetTranslations(int newspaperId);
        List<NewspaperTranslation> UpdateTranslations(int newspaperId, List<NewspaperTranslation> translations);
    }

    public class NewspaperTranslationService : INewspaperTranslationService, IHandleAsync<NewspaperDeletedEvent>
    {
        private readonly INewspaperTranslationRepository _newspaperTranslationRepository;
        private readonly Logger _logger;

        public NewspaperTranslationService(INewspaperTranslationRepository newspaperTranslationRepository, Logger logger)
        {
            _newspaperTranslationRepository = newspaperTranslationRepository;
            _logger = logger;
        }

        public List<NewspaperTranslation> GetTranslations()
        {
            return _newspaperTranslationRepository.All().ToList();
        }

        public List<NewspaperTranslation> GetTranslations(int newspaperId)
        {
            return _newspaperTranslationRepository.GetTranslations(newspaperId);
        }

        public List<NewspaperTranslation> UpdateTranslations(int newspaperId, List<NewspaperTranslation> translations)
        {
            var toAdd = new List<NewspaperTranslation>();
            var toUpdate = new List<NewspaperTranslation>();
            var existing = GetTranslations(newspaperId);

            translations.ForEach(translation =>
            {
                var existingTranslation = existing.FirstOrDefault(e => e.Language == translation.Language);

                translation.NewspaperId = newspaperId;

                if (existingTranslation == null)
                {
                    toAdd.Add(translation);
                }
                else
                {
                    translation.Id = existingTranslation.Id;

                    toUpdate.Add(translation);
                    existing.Remove(existingTranslation);
                }
            });

            _newspaperTranslationRepository.InsertMany(toAdd);
            _newspaperTranslationRepository.UpdateMany(toUpdate);
            _newspaperTranslationRepository.DeleteMany(existing);

            return translations;
        }

        public void HandleAsync(NewspaperDeletedEvent message)
        {
            _newspaperTranslationRepository.DeleteTranslations(message.Newspaper.Select(s => s.Id).ToList());
        }
    }
}
