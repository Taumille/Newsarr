using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Blocklisting
{
    [TestFixture]
    public class BlocklistRepositoryFixture : DbTest<BlocklistRepository, Blocklist>
    {
        private Blocklist _blocklist;
        private Newspaper _newspaper1;
        private Newspaper _newspaper2;

        [SetUp]
        public void Setup()
        {
            _blocklist = new Blocklist
                     {
                         NewspaperId = 12345,
                         IssueIds = new List<int> { 1 },
                         Quality = new QualityModel(Quality.Bluray720p),
                         Languages = new List<Language> { Language.English },
                         SourceTitle = "newspaper.title.s01e01",
                         Date = DateTime.UtcNow
                     };

            _newspaper1 = Builder<Newspaper>.CreateNew()
                                      .With(s => s.Id = 7)
                                      .Build();

            _newspaper2 = Builder<Newspaper>.CreateNew()
                                      .With(s => s.Id = 8)
                                      .Build();
        }

        [Test]
        public void should_be_able_to_write_to_database()
        {
            Subject.Insert(_blocklist);
            Subject.All().Should().HaveCount(1);
        }

        [Test]
        public void should_should_have_issue_ids()
        {
            Subject.Insert(_blocklist);

            Subject.All().First().IssueIds.Should().Contain(_blocklist.IssueIds);
        }

        [Test]
        public void should_check_for_blocklisted_title_case_insensative()
        {
            Subject.Insert(_blocklist);

            Subject.BlocklistedByTitle(_blocklist.NewspaperId, _blocklist.SourceTitle.ToUpperInvariant()).Should().HaveCount(1);
        }

        [Test]
        public void should_delete_blocklists_by_newspaperId()
        {
            var blocklistItems = Builder<Blocklist>.CreateListOfSize(5)
                .TheFirst(1)
                .With(c => c.NewspaperId = _newspaper2.Id)
                .TheRest()
                .With(c => c.NewspaperId = _newspaper1.Id)
                .All()
                .With(c => c.Quality = new QualityModel())
                .With(c => c.Languages = new List<Language>())
                .With(c => c.IssueIds = new List<int> { 1 })
                .BuildListOfNew();

            Db.InsertMany(blocklistItems);

            Subject.DeleteForNewspaperIds(new List<int> { _newspaper1.Id });

            var removedNewspaperBlocklists = Subject.BlocklistedByNewspaper(_newspaper1.Id);
            var nonRemovedNewspaperBlocklists = Subject.BlocklistedByNewspaper(_newspaper2.Id);

            removedNewspaperBlocklists.Should().HaveCount(0);
            nonRemovedNewspaperBlocklists.Should().HaveCount(1);
        }
    }
}
