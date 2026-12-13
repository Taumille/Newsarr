using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download.DownloadHistoryTests
{
    [TestFixture]
    public class DownloadHistoryRepositoryFixture : DbTest<DownloadHistoryRepository, DownloadHistory>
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
        public void should_delete_history_items_by_newspaperId()
        {
            var items = Builder<DownloadHistory>.CreateListOfSize(5)
                .TheFirst(1)
                .With(c => c.Id = 0)
                .With(c => c.NewspaperId = _newspaper2.Id)
                .TheRest()
                .With(c => c.Id = 0)
                .With(c => c.NewspaperId = _newspaper1.Id)
                .BuildListOfNew();

            Db.InsertMany(items);

            Subject.DeleteByNewspaperIds(new List<int> { _newspaper1.Id });

            var removedItems = Subject.All().Where(h => h.NewspaperId == _newspaper1.Id);
            var nonRemovedItems = Subject.All().Where(h => h.NewspaperId == _newspaper2.Id);

            removedItems.Should().HaveCount(0);
            nonRemovedItems.Should().HaveCount(1);
        }
    }
}
