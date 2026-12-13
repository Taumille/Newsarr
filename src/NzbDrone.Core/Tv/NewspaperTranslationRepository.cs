using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Tv
{
    public interface INewspaperTranslationRepository : IBasicRepository<NewspaperTranslation>
    {
        List<NewspaperTranslation> GetTranslations(int newspaperId);
        void DeleteTranslations(List<int> newspaperIds);
    }

    public class NewspaperTranslationRepository : BasicRepository<NewspaperTranslation>, INewspaperTranslationRepository
    {
        public NewspaperTranslationRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<NewspaperTranslation> GetTranslations(int newspaperId)
        {
            return Query(c => c.NewspaperId == newspaperId);
        }

        public void DeleteTranslations(List<int> newspaperIds)
        {
            Delete(t => newspaperIds.Contains(t.NewspaperId));
        }
    }
}
