using System.Linq;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Housekeeping.Housekeepers
{
    public class UpdateCleanTitleForNewspaper : IHousekeepingTask
    {
        private readonly INewspaperRepository _newspaperRepository;

        public UpdateCleanTitleForNewspaper(INewspaperRepository newspaperRepository)
        {
            _newspaperRepository = newspaperRepository;
        }

        public void Clean()
        {
            var newspaper = _newspaperRepository.All().ToList();

            newspaper.ForEach(s =>
            {
                var cleanTitle = s.Title.CleanNewspaperTitle();
                if (s.CleanTitle != cleanTitle)
                {
                    s.CleanTitle = cleanTitle;
                    _newspaperRepository.Update(s);
                }
            });
        }
    }
}
