using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MediaFileRepositoryFixture : DbTest<MediaFileRepository, IssueFile>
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
        public void get_files_by_newspaper()
        {
            var files = Builder<IssueFile>.CreateListOfSize(10)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel(Quality.Bluray720p))
                .Random(4)
                .With(s => s.NewspaperId = 12)
                .BuildListOfNew();

            Db.InsertMany(files);

            var newspaperFiles = Subject.GetFilesByNewspaper(12);

            newspaperFiles.Should().HaveCount(4);
            newspaperFiles.Should().OnlyContain(c => c.NewspaperId == 12);
        }

        [Test]
        public void should_delete_files_by_newspaperId()
        {
            var items = Builder<IssueFile>.CreateListOfSize(5)
                .TheFirst(1)
                .With(c => c.NewspaperId = _newspaper2.Id)
                .TheRest()
                .With(c => c.NewspaperId = _newspaper1.Id)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Quality = new QualityModel(Quality.Bluray1080p))
                .With(c => c.Languages = new List<Language> { Language.English })
                .BuildListOfNew();

            Db.InsertMany(items);

            Subject.DeleteForNewspaper(new List<int> { _newspaper1.Id });

            var removedItems = Subject.GetFilesByNewspaper(_newspaper1.Id);
            var nonRemovedItems = Subject.GetFilesByNewspaper(_newspaper2.Id);

            removedItems.Should().HaveCount(0);
            nonRemovedItems.Should().HaveCount(1);
        }
    }
}
