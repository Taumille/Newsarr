using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.HistoryTests
{
    [TestFixture]
    public class HistoryRepositoryFixture : DbTest<HistoryRepository, IssueHistory>
    {
        private Newspaper _newspaper1;
        private Newspaper _newspaper2;

        [SetUp]
        public void Setup()
        {
            _newspaper1 = Builder<Newspaper>.CreateNew()
                                      .With(s => s.Id = 7)
                                      .Build();

            _newspaper2 = Builder<Newspaper>.CreateNew()
                                      .With(s => s.Id = 8)
                                      .Build();
        }

        [Test]
        public void should_read_write_dictionary()
        {
            var history = Builder<IssueHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel())
                .BuildNew();

            history.Data.Add("key1", "value1");
            history.Data.Add("key2", "value2");

            Subject.Insert(history);

            StoredModel.Data.Should().HaveCount(2);
        }

        [Test]
        public void should_get_download_history()
        {
            var historyBluray = Builder<IssueHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.Bluray1080p))
                .With(c => c.NewspaperId = 12)
                .With(c => c.EventType = IssueHistoryEventType.Grabbed)
                .BuildNew();

            var historyDvd = Builder<IssueHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.DVD))
                .With(c => c.NewspaperId = 12)
                .With(c => c.EventType = IssueHistoryEventType.Grabbed)
             .BuildNew();

            Subject.Insert(historyBluray);
            Subject.Insert(historyDvd);

            var downloadHistory = Subject.FindDownloadHistory(12, new QualityModel(Quality.Bluray1080p));

            downloadHistory.Should().HaveCount(1);
        }

        [Test]
        public void should_delete_history_items_by_newspaperId()
        {
            var items = Builder<IssueHistory>.CreateListOfSize(5)
                .TheFirst(1)
                .With(c => c.NewspaperId = _newspaper2.Id)
                .TheRest()
                .With(c => c.NewspaperId = _newspaper1.Id)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Quality = new QualityModel(Quality.Bluray1080p))
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.EventType = IssueHistoryEventType.Grabbed)
                .BuildListOfNew();

            Db.InsertMany(items);

            Subject.DeleteForNewspaper(new List<int> { _newspaper1.Id });

            var dbItems = Subject.All();
            var removedItems = dbItems.Where(h => h.NewspaperId == _newspaper1.Id);
            var nonRemovedItems = dbItems.Where(h => h.NewspaperId == _newspaper2.Id);

            removedItems.Should().HaveCount(0);
            nonRemovedItems.Should().HaveCount(1);
        }
    }
}
